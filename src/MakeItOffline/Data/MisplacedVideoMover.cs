using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Data;

/// <summary>A channel's video the app downloaded into its own download folder instead of the channel's folder.</summary>
public sealed record MisplacedVideo(int VideoId, string Title, int ChannelId, string ChannelName, string FilePath, string TargetFolder);

/// <summary>What moving misplaced videos did. Each skipped entry says which video and why.</summary>
public sealed record MisplacedMoveResult(int Moved, IReadOnlyList<string> Skipped);

/// <summary>
/// Moves videos the app downloaded into its own download folder (for example Videos\Make-It-Offline) into
/// their channel's folder, with their thumbnail, info file, subtitles and unfinished download, and updates
/// the library to the new paths. Never overwrites a file and moves nothing to a drive that is not available.
/// </summary>
public sealed class MisplacedVideoMover
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly ILoggerService _logger;

    public MisplacedVideoMover(IDbContextFactory<MakeItOfflineDbContext> contextFactory, ILoggerService logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    /// <summary>
    /// The channel videos whose file is inside the app's download folder while their channel has (or gets) a
    /// folder outside it. Changes nothing.
    /// </summary>
    /// <param name="appDownloadFolder">The app's own download folder.</param>
    /// <param name="fallbackLibraryFolder">Tartube's data folder, for channels without any folder to go by.</param>
    /// <param name="channelId">Only this channel's videos; all channels when null.</param>
    public async Task<IReadOnlyList<MisplacedVideo>> FindAsync(
        string appDownloadFolder,
        string? fallbackLibraryFolder,
        int? channelId = null,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var videos = (await context.Videos.AsNoTracking()
                .Where(v => v.ChannelId != null && v.FilePath != null && v.FilePath != "" && !v.IsArchived)
                .Where(v => channelId == null || v.ChannelId == channelId)
                .Select(v => new { v.Id, v.Title, ChannelId = v.ChannelId!.Value, FilePath = v.FilePath! })
                .ToListAsync(cancellationToken))
            .Where(v => LibraryFolderRepair.IsInside(v.FilePath, appDownloadFolder))
            .ToList();
        if (videos.Count == 0)
            return Array.Empty<MisplacedVideo>();

        var channels = await context.Channels.AsNoTracking()
            .Select(c => new { c.Id, c.Name, c.DownloadFolder })
            .ToListAsync(cancellationToken);
        var libraryRoot = LibraryFolderRepair.PickLibraryRoot(channels
                .Where(c => !string.IsNullOrWhiteSpace(c.DownloadFolder) && !LibraryFolderRepair.IsInside(c.DownloadFolder!, appDownloadFolder))
                .Select(c => c.DownloadFolder!))
            ?? fallbackLibraryFolder;

        var result = new List<MisplacedVideo>();
        foreach (var group in videos.GroupBy(v => v.ChannelId))
        {
            var channel = channels.FirstOrDefault(c => c.Id == group.Key);
            if (channel == null)
                continue;
            var target = await ChannelFolderAsync(context, channel.Id, channel.Name, channel.DownloadFolder,
                appDownloadFolder, libraryRoot, cancellationToken);
            if (target == null || LibraryFolderRepair.IsInside(target, appDownloadFolder))
            {
                _logger.LogInformation("Misplaced videos of channel {Channel} stay: it has no folder outside {AppFolder}",
                    channel.Name, appDownloadFolder);
                continue;
            }

            result.AddRange(group.Select(v => new MisplacedVideo(v.Id, v.Title, channel.Id, channel.Name, v.FilePath, target)));
        }

        _logger.LogInformation("Found {Count} misplaced videos in {Channels} channels inside {AppFolder}",
            result.Count, result.Select(v => v.ChannelId).Distinct().Count(), appDownloadFolder);
        return result;
    }

    /// <summary>
    /// Moves each video's files into its channel's folder and saves the new paths. A video is skipped, not
    /// overwritten, when a file of the same name is already there, and skipped when the channel's drive is not
    /// available. The channel keeps the folder for its next downloads. Empty folders left in the app's
    /// download folder are removed.
    /// </summary>
    public async Task<MisplacedMoveResult> MoveAsync(
        IReadOnlyList<MisplacedVideo> videos,
        string appDownloadFolder,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var skipped = new List<string>();
        var moved = 0;
        var emptied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var done = 0;

        foreach (var item in videos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var outcome = await MoveOneAsync(item, appDownloadFolder, emptied, cancellationToken);
                if (outcome == null)
                {
                    moved++;
                }
                else
                {
                    skipped.Add($"{item.Title}: {outcome}");
                    _logger.LogWarning("Did not move {File} to {Folder}: {Reason}", item.FilePath, item.TargetFolder, outcome);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbUpdateException)
            {
                skipped.Add($"{item.Title}: {ex.Message}");
                _logger.LogError(ex, "Could not move {File} to {Folder}", item.FilePath, item.TargetFolder);
            }

            progress?.Report(++done);
        }

        foreach (var folder in emptied)
            RemoveEmptyFolders(folder, appDownloadFolder);

        _logger.LogInformation("Moved {Moved} misplaced videos into their channel folders, skipped {Skipped}",
            moved, skipped.Count);
        return new MisplacedMoveResult(moved, skipped);
    }

    internal const string DriveUnavailable = "its folder's drive is not available";

    /// <returns>Null when moved, otherwise why not.</returns>
    private async Task<string?> MoveOneAsync(
        MisplacedVideo item,
        string appDownloadFolder,
        HashSet<string> emptied,
        CancellationToken cancellationToken)
    {
        // The channel folder, or the library folder it goes in, must already be there: when it is not, its drive
        // (an external disk or network share) is not connected and nothing may be created in its place
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(item.TargetFolder));
        if (!Directory.Exists(item.TargetFolder) && (parent == null || !Directory.Exists(parent)))
            return $"{DriveUnavailable} ({item.TargetFolder})";

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var video = await context.Videos
            .Include(v => v.SubtitleFiles)
            .Include(v => v.Channel)
            .FirstOrDefaultAsync(v => v.Id == item.VideoId, cancellationToken);
        if (video == null)
            return "it is no longer in the library";
        if (string.IsNullOrEmpty(video.FilePath) || !string.Equals(video.FilePath, item.FilePath, StringComparison.OrdinalIgnoreCase))
            return "it moved since the list was made";
        if (!File.Exists(video.FilePath))
            return $"its file is missing ({video.FilePath})";

        var videoFolder = Path.GetDirectoryName(video.FilePath)!;
        var moves = new List<(string From, string To, Action<string> Save)>
        {
            (video.FilePath, Destination(video.FilePath, videoFolder, item.TargetFolder), path => video.FilePath = path)
        };
        AddIfPresent(video.ThumbnailFilePath, path => video.ThumbnailFilePath = path);
        AddIfPresent(video.InfoJsonPath, path => video.InfoJsonPath = path);
        AddIfPresent(video.PartialFilePath, path => video.PartialFilePath = path);
        foreach (var subtitle in video.SubtitleFiles)
            AddIfPresent(subtitle.FilePath, path => subtitle.FilePath = path);

        var taken = moves.FirstOrDefault(m => File.Exists(m.To));
        if (taken.To != null)
            return $"a file with the same name is already there ({taken.To})";

        var done = new List<(string From, string To)>();
        try
        {
            foreach (var (from, to, save) in moves)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Move(from, to);
                done.Add((from, to));
                save(to);
                _logger.LogInformation("Moved {From} to {To}", from, to);
            }

            // The channel downloads into this folder from now on
            if (video.Channel != null &&
                (string.IsNullOrWhiteSpace(video.Channel.DownloadFolder) ||
                 LibraryFolderRepair.IsInside(video.Channel.DownloadFolder, appDownloadFolder)))
            {
                _logger.LogInformation("Channel {Channel} now downloads to {Folder}", video.Channel.Name, item.TargetFolder);
                video.Channel.DownloadFolder = item.TargetFolder;
            }

            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Put back what was moved, so the library and the files keep matching
            foreach (var (from, to) in done.AsEnumerable().Reverse())
            {
                try
                {
                    File.Move(to, from);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.LogError(ex, "Could not move {To} back to {From}", to, from);
                }
            }

            throw;
        }

        foreach (var (from, _) in done)
            emptied.Add(Path.GetDirectoryName(from)!);
        return null;

        void AddIfPresent(string? path, Action<string> save)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path) &&
                !moves.Any(m => string.Equals(m.From, path, StringComparison.OrdinalIgnoreCase)))
                moves.Add((path, Destination(path, videoFolder, item.TargetFolder), save));
        }
    }

    /// <summary>
    /// Where a file goes in the channel folder: at the same place relative to the video's folder (a thumbnail
    /// in .thumbs stays in .thumbs), or directly in the channel folder when it was somewhere else.
    /// </summary>
    internal static string Destination(string file, string videoFolder, string targetFolder)
    {
        var relative = Path.GetRelativePath(videoFolder, file);
        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? Path.Combine(targetFolder, Path.GetFileName(file))
            : Path.Combine(targetFolder, relative);
    }

    /// <summary>
    /// The channel's folder: its saved folder unless that is inside the app's folder, else where most of its
    /// other videos are, else a folder named after it in the library. Null when there is nothing to go by.
    /// </summary>
    private static async Task<string?> ChannelFolderAsync(
        MakeItOfflineDbContext context,
        int channelId,
        string name,
        string? saved,
        string appDownloadFolder,
        string? libraryRoot,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(saved) && !LibraryFolderRepair.IsInside(saved, appDownloadFolder))
            return saved;

        var paths = await context.Videos.AsNoTracking()
            .Where(v => v.ChannelId == channelId && v.FilePath != null && v.FilePath != "")
            .Select(v => v.FilePath!)
            .ToListAsync(cancellationToken);
        return LibraryFolderRepair.PickFolder(paths, appDownloadFolder)
               ?? (libraryRoot == null ? null : LibraryFolderRepair.ChannelFolderInLibrary(libraryRoot, name));
    }

    /// <summary>Removes the folder and its parents while they are empty and inside (not equal to) the app's folder.</summary>
    private void RemoveEmptyFolders(string folder, string appDownloadFolder)
    {
        var appRoot = Path.TrimEndingDirectorySeparator(appDownloadFolder);
        var current = Path.TrimEndingDirectorySeparator(folder);
        while (!string.Equals(current, appRoot, StringComparison.OrdinalIgnoreCase) &&
               LibraryFolderRepair.IsInside(current, appDownloadFolder))
        {
            try
            {
                if (!Directory.Exists(current) || Directory.EnumerateFileSystemEntries(current).Any())
                    return;
                Directory.Delete(current);
                _logger.LogInformation("Removed empty folder {Folder}", current);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning("Could not remove empty folder {Folder}: {Error}", current, ex.Message);
                return;
            }

            current = Path.GetDirectoryName(current);
            if (current == null)
                return;
        }
    }
}
