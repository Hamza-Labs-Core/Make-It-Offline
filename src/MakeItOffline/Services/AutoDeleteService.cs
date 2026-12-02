using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Services;

/// <summary>A downloaded video auto-delete would remove.</summary>
public sealed record AutoDeleteCandidate(int VideoId, string Title, string FilePath, long Bytes, DateTime DownloadedAt)
{
    public string Text => $"{DiskSpace.Format(Bytes)}  {Title}  (downloaded {DownloadedAt.ToLocalTime():yyyy-MM-dd})";
}

/// <summary>What a run of auto-delete did.</summary>
public sealed record AutoDeleteResult(int Deleted, long FreedBytes, int Skipped, IReadOnlyList<string> Lines)
{
    /// <summary>"Auto-delete: 12 videos, 8.4 GB (1 skipped)"</summary>
    public string Summary => $"Auto-delete: {Deleted} video{(Deleted == 1 ? "" : "s")}, {DiskSpace.Format(FreedBytes)}" +
                             (Skipped > 0 ? $" ({Skipped} skipped)" : "");

    public string Report => string.Join(Environment.NewLine, new[] { Summary }.Concat(Lines));
}

public interface IAutoDeleteService
{
    /// <summary>The videos the current settings would delete, oldest first. Changes nothing.</summary>
    Task<IReadOnlyList<AutoDeleteCandidate>> PreviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Deletes the files of the videos <see cref="PreviewAsync"/> lists and keeps their library rows.</summary>
    Task<AutoDeleteResult> DeleteAsync(CancellationToken cancellationToken = default);

    /// <summary>Whether auto-delete is on and did not run by itself in the last day.</summary>
    bool IsDue();
}

/// <summary>Runs auto-delete as a History operation, by itself once a day or from Delete now.</summary>
public static class AutoDeleteRunner
{
    /// <summary>Runs auto-delete as a History operation ("Auto-delete: 12 videos, 8.4 GB") with its output.</summary>
    public static async Task<AutoDeleteResult> RecordAsync(IAutoDeleteService autoDelete, IOperationsHistoryService? history,
        CancellationToken cancellationToken = default)
    {
        var operation = history?.AddOperation(OperationType.Cleanup, "Auto-delete", "Deleting old downloads...");
        try
        {
            var result = await autoDelete.DeleteAsync(cancellationToken);
            if (operation != null)
            {
                operation.Title = result.Summary;
                foreach (var line in result.Lines)
                    operation.AppendOutput(line);
                history!.Complete(operation,
                    result.Skipped > 0 && result.Deleted == 0 ? OperationStatus.Failed : OperationStatus.Completed,
                    result.Skipped > 0 ? $"{result.Skipped} skipped; the output says why" : null);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (operation != null)
                history!.Complete(operation, OperationStatus.Failed, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Waits <paramref name="firstDelay"/> (5 minutes after startup), then every <paramref name="interval"/> runs
    /// auto-delete when it is due, remembers when it ran and saves the settings.
    /// </summary>
    public static async Task RunInBackgroundAsync(IAutoDeleteService autoDelete, Func<AppSettings> settings,
        IOperationsHistoryService? history, Func<AppSettings, Task> saveSettings, TimeSpan firstDelay, TimeSpan interval,
        Func<DateTime>? utcNow = null, CancellationToken cancellationToken = default)
    {
        var logger = LoggerService.ForContext<AutoDeleteService>();
        utcNow ??= () => DateTime.UtcNow;
        try
        {
            await Task.Delay(firstDelay, cancellationToken);
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    if (autoDelete.IsDue())
                    {
                        logger.LogInformation("Auto-delete is due: running in the background");
                        var result = await RecordAsync(autoDelete, history, cancellationToken);
                        var current = settings();
                        current.AutoDeleteLastRunUtc = utcNow();
                        await saveSettings(current);
                        logger.LogInformation("Background {Summary}", result.Summary);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Background auto-delete failed");
                }

                await Task.Delay(interval, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogDebug("Background auto-delete stopped");
        }
    }
}

/// <summary>
/// Deletes downloaded videos older than N days (Settings > Storage), optionally only watched ones, never archived
/// ones and by default never favourites. The video file and its side files are deleted; the library row is kept with
/// <see cref="Video.FileRemovedAt"/>, so <see cref="Data.Repositories.IVideoRepository.IsDownloadedByVideoIdAsync"/>
/// still knows it and the next channel check does not offer it again. A video whose drive is not available is skipped.
/// </summary>
public sealed class AutoDeleteService : IAutoDeleteService
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly Func<AppSettings> _settings;
    private readonly Func<DateTime> _utcNow;
    private readonly ILoggerService _logger;
    private readonly SemaphoreSlim _running = new(1, 1);

    public AutoDeleteService(IDbContextFactory<MakeItOfflineDbContext> contextFactory, Func<AppSettings> settings, Func<DateTime>? utcNow = null)
    {
        _contextFactory = contextFactory;
        _settings = settings;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _logger = LoggerService.ForContext<AutoDeleteService>();
    }

    /// <summary>
    /// The videos to delete: downloaded, with a file, not removed already, never archived, older than the setting
    /// (strictly), not a favourite when favourites are kept, and watched when only watched ones go. Oldest first.
    /// </summary>
    public static IReadOnlyList<Video> SelectCandidates(IEnumerable<Video> videos, ISet<int> watchedIds, AppSettings settings, DateTime nowUtc)
    {
        if (settings.AutoDeleteOlderThanDays <= 0)
            return [];
        var cutoff = nowUtc.AddDays(-settings.AutoDeleteOlderThanDays);
        return videos
            .Where(v => v.Status == DownloadStatus.Complete)
            .Where(v => !string.IsNullOrWhiteSpace(v.FilePath) && v.FileRemovedAt == null)
            .Where(v => !v.IsArchived)
            .Where(v => v.DownloadedAt is { } at && at < cutoff)
            .Where(v => !settings.AutoDeleteKeepFavorites || !v.IsFavorite)
            .Where(v => !settings.AutoDeleteOnlyWatched || watchedIds.Contains(v.Id))
            .OrderBy(v => v.DownloadedAt)
            .ToList();
    }

    public async Task<IReadOnlyList<AutoDeleteCandidate>> PreviewAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var videos = await LoadCandidatesAsync(context, _settings(), cancellationToken);
        _logger.LogInformation("Auto-delete preview: {Count} videos, {Bytes}", videos.Count,
            DiskSpace.Format(videos.Sum(v => v.FileSizeBytes ?? 0)));
        return videos.Select(ToCandidate).ToList();
    }

    public bool IsDue()
    {
        var settings = _settings();
        return settings.AutoDeleteEnabled &&
               (settings.AutoDeleteLastRunUtc is not { } last || _utcNow() - last >= TimeSpan.FromDays(1));
    }

    public async Task<AutoDeleteResult> DeleteAsync(CancellationToken cancellationToken = default)
    {
        await _running.WaitAsync(cancellationToken);
        try
        {
            var settings = _settings();
            _logger.LogInformation("Auto-delete started: OlderThanDays={Days}, OnlyWatched={OnlyWatched}, KeepFavorites={KeepFavorites}",
                settings.AutoDeleteOlderThanDays, settings.AutoDeleteOnlyWatched, settings.AutoDeleteKeepFavorites);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var candidates = await LoadCandidatesAsync(context, settings, cancellationToken, tracked: true);
            var candidateIds = candidates.Select(v => v.Id).ToHashSet();

            // A file another library video still uses (the same download listed twice) is never deleted
            var usedElsewhere = (await context.Videos.AsNoTracking()
                    .Where(v => v.FileRemovedAt == null && !candidateIds.Contains(v.Id))
                    .Select(v => new { v.FilePath, v.ThumbnailFilePath, v.InfoJsonPath })
                    .ToListAsync(cancellationToken))
                .SelectMany(v => new[] { v.FilePath, v.ThumbnailFilePath, v.InfoJsonPath })
                .Where(p => !string.IsNullOrEmpty(p))
                .Select(p => Path.GetFullPath(p!))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var lines = new List<string>();
            var deleted = 0;
            var skipped = 0;
            long freed = 0;
            foreach (var video in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var outcome = DeleteFiles(video, usedElsewhere);
                if (outcome.Problem != null)
                {
                    skipped++;
                    lines.Add($"Skipped '{video.Title}': {outcome.Problem}");
                    _logger.LogWarning("Auto-delete skipped VideoId={VideoId}, Path={Path}: {Reason}", video.Id, video.FilePath ?? "", outcome.Problem);
                    continue;
                }

                deleted++;
                freed += outcome.Bytes;
                lines.Add($"Deleted '{video.Title}' ({DiskSpace.Format(outcome.Bytes)})");
                video.FileRemovedAt = _utcNow();
                video.FilePath = null;
                video.PartialFilePath = null;
                if (outcome.Removed.Contains(video.ThumbnailFilePath ?? ""))
                    video.ThumbnailFilePath = null;
                if (outcome.Removed.Contains(video.InfoJsonPath ?? ""))
                    video.InfoJsonPath = null;
                foreach (var subtitle in video.SubtitleFiles.Where(s => outcome.Removed.Contains(s.FilePath ?? "")).ToList())
                    context.SubtitleFiles.Remove(subtitle);
                // Saved per video, so files already gone always match the library
                await context.SaveChangesAsync(cancellationToken);
            }

            var result = new AutoDeleteResult(deleted, freed, skipped, lines);
            _logger.LogInformation("{Summary}", result.Summary);
            return result;
        }
        finally
        {
            _running.Release();
        }
    }

    private async Task<List<Video>> LoadCandidatesAsync(MakeItOfflineDbContext context, AppSettings settings, CancellationToken cancellationToken, bool tracked = false)
    {
        if (settings.AutoDeleteOlderThanDays <= 0)
            return [];
        var now = _utcNow();
        var cutoff = now.AddDays(-settings.AutoDeleteOlderThanDays);
        var query = context.Videos
            .Where(v => v.Status == DownloadStatus.Complete && v.FilePath != null && v.FileRemovedAt == null &&
                        !v.IsArchived && v.DownloadedAt != null && v.DownloadedAt < cutoff);
        if (settings.AutoDeleteKeepFavorites)
            query = query.Where(v => !v.IsFavorite);
        var videos = tracked
            ? await query.Include(v => v.SubtitleFiles).ToListAsync(cancellationToken)
            : await query.AsNoTracking().ToListAsync(cancellationToken);
        var ids = videos.Select(v => v.Id).ToList();
        var watched = settings.AutoDeleteOnlyWatched
            ? (await context.WatchHistories.AsNoTracking().Where(w => w.IsWatched && ids.Contains(w.VideoId))
                .Select(w => w.VideoId).ToListAsync(cancellationToken)).ToHashSet()
            : [];
        return SelectCandidates(videos, watched, settings, now).ToList();
    }

    private sealed record FileOutcome(string? Problem, long Bytes, HashSet<string> Removed);

    /// <summary>
    /// Deletes the video file, the side files next to it that belong to it by name, and its recorded thumbnail, info
    /// file, subtitles and unfinished download. Nothing is deleted when the video's drive or folder is not available.
    /// </summary>
    private FileOutcome DeleteFiles(Video video, HashSet<string> usedElsewhere)
    {
        var removed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var path = video.FilePath!;
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new FileOutcome($"its path is not valid ({ex.Message})", 0, removed);
        }

        // A disconnected drive or share is not "missing files": leave the video alone
        var root = DiskSpace.RootOf(full);
        var folder = Path.GetDirectoryName(full);
        if (root == null || !Directory.Exists(root) || folder == null || !Directory.Exists(folder))
            return new FileOutcome($"{Data.MisplacedVideoMover.DriveUnavailable} ({folder ?? full})", 0, removed);
        if (usedElsewhere.Contains(full))
            return new FileOutcome("another library video uses the same file", 0, removed);

        var files = new List<string>();
        if (File.Exists(full))
            files.Add(full);
        files.AddRange(Data.MisplacedVideoMover.CompanionFiles(full));
        foreach (var recorded in new[] { video.ThumbnailFilePath, video.InfoJsonPath, video.PartialFilePath }
                     .Concat(video.SubtitleFiles.Select(s => s.FilePath)))
        {
            if (string.IsNullOrWhiteSpace(recorded))
                continue;
            try
            {
                var recordedFull = Path.GetFullPath(recorded);
                if (File.Exists(recordedFull) && Data.MisplacedVideoMover.IsCompanionExtension(recordedFull))
                    files.Add(recordedFull);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                _logger.LogDebug("Auto-delete ignores a bad recorded path {Path}: {Error}", recorded, ex.Message);
            }
        }

        long bytes = 0;
        var problems = new List<string>();
        foreach (var file in files.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (usedElsewhere.Contains(file))
            {
                _logger.LogInformation("Auto-delete keeps {File}: another library video uses it", file);
                continue;
            }

            try
            {
                var size = new FileInfo(file).Length;
                File.Delete(file);
                bytes += size;
                removed.Add(file);
                _logger.LogInformation("Auto-delete deleted {File} ({Size}) of VideoId={VideoId}", file, DiskSpace.Format(size), video.Id);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{Path.GetFileName(file)}: {ex.Message}");
                _logger.LogWarning("Auto-delete could not delete {File}: {Error}", file, ex.Message);
            }
        }

        // The video file is what matters: if it could not go, the row keeps its path and the next run tries again
        if (File.Exists(full))
            return new FileOutcome($"could not delete the file ({string.Join("; ", problems)})", bytes, removed);

        // The recorded paths may be relative; compare in the form the row has
        foreach (var recorded in new[] { video.ThumbnailFilePath, video.InfoJsonPath }.Concat(video.SubtitleFiles.Select(s => s.FilePath)))
        {
            if (!string.IsNullOrWhiteSpace(recorded) && removed.Contains(Path.GetFullPath(recorded)))
                removed.Add(recorded);
        }

        return new FileOutcome(null, bytes, removed);
    }

    private static AutoDeleteCandidate ToCandidate(Video v) =>
        new(v.Id, v.Title, v.FilePath!, v.FileSizeBytes ?? 0, v.DownloadedAt ?? DateTime.MinValue);
}
