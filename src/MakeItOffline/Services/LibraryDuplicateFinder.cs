using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Services;

/// <summary>A library video in a group of duplicates.</summary>
public sealed record DuplicateVideo(int Id, string Title, string Url, string? Channel, string? FilePath, long? SizeBytes)
{
    public string? Folder => string.IsNullOrEmpty(FilePath) ? null : Path.GetDirectoryName(FilePath);
}

/// <summary>Videos that are the same: by video ID, or by file contents.</summary>
public sealed record DuplicateGroup(string Reason, IReadOnlyList<DuplicateVideo> Videos);

/// <summary>
/// Finds the same video more than once in the library (after a Tartube import it can sit in two channels or
/// folders): by video ID, and on request by the contents of the files. Only files with no stored hash, and only
/// those whose size another file shares, are hashed; hashes are stored, so the next search is quick.
/// Removing a duplicate removes the library row; with "also delete files", the video and the side files the
/// library recorded or that belong to it by name (as <see cref="Data.MisplacedVideoMover"/> finds them), nothing else.
/// </summary>
public sealed class LibraryDuplicateFinder
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly IHashService _hashService;
    private readonly ILoggerService _logger;

    public LibraryDuplicateFinder(IDbContextFactory<MakeItOfflineDbContext> contextFactory, IHashService hashService, ILoggerService logger)
    {
        _contextFactory = contextFactory;
        _hashService = hashService;
        _logger = logger;
    }

    /// <param name="compareFiles">Also hash files of the same size and group identical ones.</param>
    /// <param name="progress">Files hashed so far, and how many will be.</param>
    public async Task<IReadOnlyList<DuplicateGroup>> FindAsync(bool compareFiles, IProgress<(int Done, int Total)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Finding duplicate videos: CompareFiles={CompareFiles}", compareFiles);
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var rows = await context.Videos.AsNoTracking()
            .Select(v => new { v.Id, v.Title, v.Url, v.FilePath, v.FileHash, v.FileSizeBytes, Channel = v.Channel != null ? v.Channel.Name : null })
            .ToListAsync(cancellationToken);

        var groups = new List<DuplicateGroup>();
        var byId = rows
            .Select(r => (Row: r, VideoId: DuplicateDetectionService.ExtractId(r.Url)))
            .Where(x => x.VideoId != null)
            .GroupBy(x => x.VideoId!, StringComparer.Ordinal)
            .Where(g => g.Count() > 1);
        foreach (var group in byId)
            groups.Add(new DuplicateGroup($"Same video ({group.Key})",
                group.Select(x => new DuplicateVideo(x.Row.Id, x.Row.Title, x.Row.Url, x.Row.Channel, x.Row.FilePath, x.Row.FileSizeBytes)).ToList()));

        if (compareFiles)
        {
            var hashes = rows.Where(r => !string.IsNullOrEmpty(r.FileHash)).ToDictionary(r => r.Id, r => r.FileHash!);
            var withFiles = rows.Where(r => !string.IsNullOrEmpty(r.FilePath) && File.Exists(r.FilePath)).ToList();
            var sizes = withFiles.ToDictionary(r => r.Id, r => new FileInfo(r.FilePath!).Length);
            var toHash = withFiles
                .Where(r => !hashes.ContainsKey(r.Id))
                .Where(r => withFiles.Count(o => o.Id != r.Id && sizes[o.Id] == sizes[r.Id]) > 0)
                .ToList();
            var done = 0;
            progress?.Report((0, toHash.Count));
            foreach (var row in toHash)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var hash = await _hashService.CalculateSha256Async(row.FilePath!, cancellationToken);
                if (!string.IsNullOrEmpty(hash))
                {
                    hashes[row.Id] = hash;
                    await context.Videos.Where(v => v.Id == row.Id).ExecuteUpdateAsync(s => s.SetProperty(v => v.FileHash, hash), cancellationToken);
                }

                progress?.Report((++done, toHash.Count));
            }

            var idGroups = groups.Select(g => g.Videos.Select(v => v.Id).ToHashSet()).ToList();
            foreach (var group in withFiles.Where(r => hashes.ContainsKey(r.Id)).GroupBy(r => hashes[r.Id]).Where(g => g.Count() > 1))
            {
                var ids = group.Select(r => r.Id).ToHashSet();
                if (idGroups.Any(set => set.SetEquals(ids)))
                    continue;
                groups.Add(new DuplicateGroup("Same file contents",
                    group.Select(r => new DuplicateVideo(r.Id, r.Title, r.Url, r.Channel, r.FilePath, sizes[r.Id])).ToList()));
            }

            _logger.LogInformation("Hashed {Count} files to compare them", toHash.Count);
        }

        _logger.LogInformation("Duplicate videos found: {Groups} groups", groups.Count);
        return groups;
    }

    /// <summary>
    /// Removes a video from the library; with <paramref name="deleteFiles"/> also its file and its side files.
    /// Returns the files deleted.
    /// </summary>
    public async Task<IReadOnlyList<string>> RemoveAsync(int videoId, bool deleteFiles, CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var video = await context.Videos.Include(v => v.SubtitleFiles).FirstOrDefaultAsync(v => v.Id == videoId, cancellationToken);
        if (video == null)
            return [];

        var files = new List<string>();
        if (deleteFiles && !string.IsNullOrEmpty(video.FilePath))
        {
            var candidates = new[] { video.FilePath, video.ThumbnailFilePath, video.InfoJsonPath, video.PartialFilePath }
                .Concat(video.SubtitleFiles.Select(s => s.FilePath))
                .Concat(Data.MisplacedVideoMover.CompanionFiles(video.FilePath))
                .Where(f => !string.IsNullOrEmpty(f))
                .Select(f => f!)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var file in candidates.Where(File.Exists))
            {
                try
                {
                    File.Delete(file);
                    files.Add(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.LogWarning("Could not delete {File}: {Error}", file, ex.Message);
                }
            }
        }

        context.Videos.Remove(video);
        await context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Duplicate removed from the library: VideoId={VideoId}, Title={Title}, FilesDeleted={Count}",
            videoId, video.Title, files.Count);
        return files;
    }
}
