using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing video archive operations
/// Archives move video files and associated media to a separate storage location
/// while preserving folder structure and updating database state
/// </summary>
public class ArchiveService : IArchiveService
{
    private readonly IVideoRepository _videoRepository;
    private readonly AppSettings _settings;
    private readonly ILoggerService _logger;
    private string _archiveFolder;

    public ArchiveService(
        IVideoRepository videoRepository,
        AppSettings settings,
        ILoggerService logger)
    {
        _videoRepository = videoRepository ?? throw new ArgumentNullException(nameof(videoRepository));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Default archive folder is {DownloadFolder}/archive
        _archiveFolder = Path.Combine(_settings.DownloadFolder, "archive");
    }

    /// <inheritdoc/>
    public async Task ArchiveVideoAsync(int videoId, string? archivePath = null)
    {
        _logger.LogInformation("ArchiveVideoAsync: Archiving video {VideoId}", videoId);

        var video = await _videoRepository.GetByIdForEditAsync(videoId);
        if (video == null)
        {
            _logger.LogError("ArchiveVideoAsync: Video {VideoId} not found", videoId);
            throw new InvalidOperationException($"Video {videoId} not found");
        }

        if (video.IsArchived)
        {
            _logger.LogWarning("ArchiveVideoAsync: Video {VideoId} is already archived", videoId);
            throw new InvalidOperationException($"Video {videoId} is already archived");
        }

        if (string.IsNullOrEmpty(video.FilePath))
        {
            _logger.LogError("ArchiveVideoAsync: Video {VideoId} has no file path", videoId);
            throw new InvalidOperationException($"Video {videoId} has no file to archive");
        }

        var targetArchivePath = archivePath ?? _archiveFolder;
        Directory.CreateDirectory(targetArchivePath);

        try
        {
            // Move video file
            var newVideoPath = MoveFileToArchive(video.FilePath, targetArchivePath);
            video.FilePath = newVideoPath;

            // Move thumbnail if exists
            if (!string.IsNullOrEmpty(video.ThumbnailFilePath) && File.Exists(video.ThumbnailFilePath))
            {
                var newThumbnailPath = MoveFileToArchive(video.ThumbnailFilePath, targetArchivePath);
                video.ThumbnailFilePath = newThumbnailPath;
            }

            // Move info.json if exists
            if (!string.IsNullOrEmpty(video.InfoJsonPath) && File.Exists(video.InfoJsonPath))
            {
                var newInfoJsonPath = MoveFileToArchive(video.InfoJsonPath, targetArchivePath);
                video.InfoJsonPath = newInfoJsonPath;
            }

            // Move partial file if exists
            if (!string.IsNullOrEmpty(video.PartialFilePath) && File.Exists(video.PartialFilePath))
            {
                var newPartialPath = MoveFileToArchive(video.PartialFilePath, targetArchivePath);
                video.PartialFilePath = newPartialPath;
            }

            // Move subtitle files if exist
            foreach (var subtitle in video.SubtitleFiles)
            {
                if (!string.IsNullOrEmpty(subtitle.FilePath) && File.Exists(subtitle.FilePath))
                {
                    var newSubtitlePath = MoveFileToArchive(subtitle.FilePath, targetArchivePath);
                    subtitle.FilePath = newSubtitlePath;
                }
            }

            // Update video archive status
            video.IsArchived = true;
            video.ArchivedAt = DateTime.UtcNow;
            video.ArchivePath = targetArchivePath;

            await _videoRepository.UpdateAsync(video);

            _logger.LogInformation("ArchiveVideoAsync: Successfully archived video {VideoId}: {Title}", videoId, video.Title);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ArchiveVideoAsync: Error archiving video {VideoId}: {Title}", videoId, video.Title);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task UnarchiveVideoAsync(int videoId)
    {
        _logger.LogInformation("UnarchiveVideoAsync: Unarchiving video {VideoId}", videoId);

        var video = await _videoRepository.GetByIdForEditAsync(videoId);
        if (video == null)
        {
            _logger.LogError("UnarchiveVideoAsync: Video {VideoId} not found", videoId);
            throw new InvalidOperationException($"Video {videoId} not found");
        }

        if (!video.IsArchived)
        {
            _logger.LogWarning("UnarchiveVideoAsync: Video {VideoId} is not archived", videoId);
            throw new InvalidOperationException($"Video {videoId} is not archived");
        }

        try
        {
            // Move video file back to download folder
            var newVideoPath = MoveFileFromArchive(video.FilePath!, _settings.DownloadFolder);
            video.FilePath = newVideoPath;

            // Move thumbnail if exists
            if (!string.IsNullOrEmpty(video.ThumbnailFilePath) && File.Exists(video.ThumbnailFilePath))
            {
                var newThumbnailPath = MoveFileFromArchive(video.ThumbnailFilePath, _settings.DownloadFolder);
                video.ThumbnailFilePath = newThumbnailPath;
            }

            // Move info.json if exists
            if (!string.IsNullOrEmpty(video.InfoJsonPath) && File.Exists(video.InfoJsonPath))
            {
                var newInfoJsonPath = MoveFileFromArchive(video.InfoJsonPath, _settings.DownloadFolder);
                video.InfoJsonPath = newInfoJsonPath;
            }

            // Move partial file if exists
            if (!string.IsNullOrEmpty(video.PartialFilePath) && File.Exists(video.PartialFilePath))
            {
                var newPartialPath = MoveFileFromArchive(video.PartialFilePath, _settings.DownloadFolder);
                video.PartialFilePath = newPartialPath;
            }

            // Move subtitle files if exist
            foreach (var subtitle in video.SubtitleFiles)
            {
                if (!string.IsNullOrEmpty(subtitle.FilePath) && File.Exists(subtitle.FilePath))
                {
                    var newSubtitlePath = MoveFileFromArchive(subtitle.FilePath, _settings.DownloadFolder);
                    subtitle.FilePath = newSubtitlePath;
                }
            }

            // Update video archive status
            video.IsArchived = false;
            video.ArchivedAt = null;
            video.ArchivePath = null;

            await _videoRepository.UpdateAsync(video);

            _logger.LogInformation("UnarchiveVideoAsync: Successfully unarchived video {VideoId}: {Title}", videoId, video.Title);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UnarchiveVideoAsync: Error unarchiving video {VideoId}: {Title}", videoId, video.Title);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Video>> GetArchivedVideosAsync()
    {
        _logger.LogDebug("GetArchivedVideosAsync: Retrieving all archived videos");

        var allVideos = await _videoRepository.GetAllAsync();
        var archivedVideos = allVideos.Where(v => v.IsArchived).ToList();

        _logger.LogInformation("GetArchivedVideosAsync: Found {Count} archived videos", archivedVideos.Count);
        return archivedVideos;
    }

    /// <inheritdoc/>
    public async Task<ArchiveStatistics> GetArchiveStatisticsAsync()
    {
        _logger.LogDebug("GetArchiveStatisticsAsync: Calculating archive statistics");

        var archivedVideos = await GetArchivedVideosAsync();
        var statistics = new ArchiveStatistics
        {
            TotalCount = archivedVideos.Count(),
            TotalSizeBytes = archivedVideos.Sum(v => v.FileSizeBytes ?? 0)
        };

        _logger.LogInformation(
            "GetArchiveStatisticsAsync: Archive contains {Count} videos, {SizeBytes} bytes",
            statistics.TotalCount,
            statistics.TotalSizeBytes);

        return statistics;
    }

    /// <inheritdoc/>
    public async Task<int> BulkArchiveAsync(
        IEnumerable<int> videoIds,
        string? archivePath = null,
        IProgress<BatchOperationProgress>? progress = null)
    {
        var ids = videoIds.ToList();
        if (ids.Count == 0)
        {
            _logger.LogInformation("BulkArchiveAsync: No video IDs provided");
            return 0;
        }

        _logger.LogInformation("BulkArchiveAsync: Starting bulk archive for {Count} videos", ids.Count);

        var archivedCount = 0;
        var totalItems = ids.Count;

        for (int i = 0; i < ids.Count; i++)
        {
            var videoId = ids[i];

            try
            {
                var video = await _videoRepository.GetByIdAsync(videoId);
                if (video != null)
                {
                    progress?.Report(new BatchOperationProgress
                    {
                        TotalItems = totalItems,
                        CompletedItems = i,
                        CurrentItem = video.Title,
                        Status = "Archiving videos..."
                    });

                    await ArchiveVideoAsync(videoId, archivePath);
                    archivedCount++;

                    _logger.LogDebug("BulkArchiveAsync: Archived video {VideoId}: {Title}", videoId, video.Title);
                }
                else
                {
                    _logger.LogWarning("BulkArchiveAsync: Video {VideoId} not found, skipping", videoId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BulkArchiveAsync: Error archiving video {VideoId}", videoId);
            }
        }

        progress?.Report(new BatchOperationProgress
        {
            TotalItems = totalItems,
            CompletedItems = totalItems,
            Status = "Archive complete"
        });

        _logger.LogInformation("BulkArchiveAsync: Completed. Archived {ArchivedCount}/{TotalCount} videos", archivedCount, totalItems);
        return archivedCount;
    }

    /// <inheritdoc/>
    public async Task<int> BulkUnarchiveAsync(
        IEnumerable<int> videoIds,
        IProgress<BatchOperationProgress>? progress = null)
    {
        var ids = videoIds.ToList();
        if (ids.Count == 0)
        {
            _logger.LogInformation("BulkUnarchiveAsync: No video IDs provided");
            return 0;
        }

        _logger.LogInformation("BulkUnarchiveAsync: Starting bulk unarchive for {Count} videos", ids.Count);

        var unarchivedCount = 0;
        var totalItems = ids.Count;

        for (int i = 0; i < ids.Count; i++)
        {
            var videoId = ids[i];

            try
            {
                var video = await _videoRepository.GetByIdAsync(videoId);
                if (video != null)
                {
                    progress?.Report(new BatchOperationProgress
                    {
                        TotalItems = totalItems,
                        CompletedItems = i,
                        CurrentItem = video.Title,
                        Status = "Unarchiving videos..."
                    });

                    await UnarchiveVideoAsync(videoId);
                    unarchivedCount++;

                    _logger.LogDebug("BulkUnarchiveAsync: Unarchived video {VideoId}: {Title}", videoId, video.Title);
                }
                else
                {
                    _logger.LogWarning("BulkUnarchiveAsync: Video {VideoId} not found, skipping", videoId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BulkUnarchiveAsync: Error unarchiving video {VideoId}", videoId);
            }
        }

        progress?.Report(new BatchOperationProgress
        {
            TotalItems = totalItems,
            CompletedItems = totalItems,
            Status = "Unarchive complete"
        });

        _logger.LogInformation("BulkUnarchiveAsync: Completed. Unarchived {UnarchivedCount}/{TotalCount} videos", unarchivedCount, totalItems);
        return unarchivedCount;
    }

    /// <inheritdoc/>
    public Task SetArchiveFolderAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Archive folder path cannot be null or empty", nameof(path));
        }

        _logger.LogInformation("SetArchiveFolderAsync: Setting archive folder to {Path}", path);

        Directory.CreateDirectory(path);
        _archiveFolder = path;

        _logger.LogDebug("SetArchiveFolderAsync: Archive folder updated successfully");
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<ArchiveIntegrityResult> VerifyArchiveIntegrityAsync()
    {
        _logger.LogInformation("VerifyArchiveIntegrityAsync: Starting archive integrity verification");

        var archivedVideos = await GetArchivedVideosAsync();
        var result = new ArchiveIntegrityResult
        {
            TotalVideosChecked = archivedVideos.Count(),
            IsValid = true
        };

        foreach (var video in archivedVideos)
        {
            // Check video file
            if (!string.IsNullOrEmpty(video.FilePath) && !File.Exists(video.FilePath))
            {
                result.IsValid = false;
                result.MissingFiles.Add(new MissingFileInfo
                {
                    VideoId = video.Id,
                    Title = video.Title,
                    FilePath = video.FilePath
                });
                _logger.LogWarning(
                    "VerifyArchiveIntegrityAsync: Missing video file for {VideoId}: {FilePath}",
                    video.Id,
                    video.FilePath);
            }

            // Check thumbnail
            if (!string.IsNullOrEmpty(video.ThumbnailFilePath) && !File.Exists(video.ThumbnailFilePath))
            {
                result.IsValid = false;
                result.MissingFiles.Add(new MissingFileInfo
                {
                    VideoId = video.Id,
                    Title = video.Title,
                    FilePath = video.ThumbnailFilePath
                });
                _logger.LogWarning(
                    "VerifyArchiveIntegrityAsync: Missing thumbnail for {VideoId}: {FilePath}",
                    video.Id,
                    video.ThumbnailFilePath);
            }

            // Check info.json
            if (!string.IsNullOrEmpty(video.InfoJsonPath) && !File.Exists(video.InfoJsonPath))
            {
                _logger.LogDebug(
                    "VerifyArchiveIntegrityAsync: Missing info.json for {VideoId}: {FilePath}",
                    video.Id,
                    video.InfoJsonPath);
            }

            // Check subtitles
            foreach (var subtitle in video.SubtitleFiles)
            {
                if (!string.IsNullOrEmpty(subtitle.FilePath) && !File.Exists(subtitle.FilePath))
                {
                    _logger.LogDebug(
                        "VerifyArchiveIntegrityAsync: Missing subtitle for {VideoId}: {FilePath}",
                        video.Id,
                        subtitle.FilePath);
                }
            }
        }

        _logger.LogInformation(
            "VerifyArchiveIntegrityAsync: Verification complete. Valid: {IsValid}, Checked: {CheckedCount}, Missing: {MissingCount}",
            result.IsValid,
            result.TotalVideosChecked,
            result.MissingFiles.Count);

        return result;
    }

    #region Private Helper Methods

    /// <summary>
    /// Moves a file to the archive folder, handling conflicts
    /// </summary>
    private string MoveFileToArchive(string sourceFilePath, string archivePath)
    {
        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException($"Source file not found: {sourceFilePath}");
        }

        var fileName = Path.GetFileName(sourceFilePath);
        var targetFilePath = Path.Combine(archivePath, fileName);

        // Handle file conflicts by adding timestamp
        if (File.Exists(targetFilePath))
        {
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            fileName = $"{fileNameWithoutExtension}_{timestamp}{extension}";
            targetFilePath = Path.Combine(archivePath, fileName);
        }

        File.Move(sourceFilePath, targetFilePath);
        _logger.LogDebug("MoveFileToArchive: Moved {Source} to {Target}", sourceFilePath, targetFilePath);

        return targetFilePath;
    }

    /// <summary>
    /// Moves a file from the archive back to the download folder
    /// </summary>
    private string MoveFileFromArchive(string sourceFilePath, string targetFolder)
    {
        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException($"Archived file not found: {sourceFilePath}");
        }

        var fileName = Path.GetFileName(sourceFilePath);
        var targetFilePath = Path.Combine(targetFolder, fileName);

        // Handle file conflicts by adding timestamp
        if (File.Exists(targetFilePath))
        {
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            fileName = $"{fileNameWithoutExtension}_{timestamp}{extension}";
            targetFilePath = Path.Combine(targetFolder, fileName);
        }

        File.Move(sourceFilePath, targetFilePath);
        _logger.LogDebug("MoveFileFromArchive: Moved {Source} to {Target}", sourceFilePath, targetFilePath);

        return targetFilePath;
    }

    #endregion
}
