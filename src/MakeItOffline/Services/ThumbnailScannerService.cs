using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Result of a thumbnail scan operation
/// </summary>
public class ThumbnailScanResult
{
    public bool Success { get; set; }
    public int TotalThumbnailsFound { get; set; }
    public int VideosUpdated { get; set; }
    public int VideosNotFound { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan Duration { get; set; }
}

/// <summary>
/// Service to scan directories for thumbnail files and update video records
/// Supports .webp, .jpg, .jpeg, .png thumbnail files
/// Works with network paths via GVFS mounts
/// </summary>
public interface IThumbnailScannerService
{
    Task<ThumbnailScanResult> ScanAsync(string downloadsPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of thumbnail scanner service
/// Scans for thumbnail files next to video files and updates database
/// </summary>
public class ThumbnailScannerService : IThumbnailScannerService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly ILogger? _logger;

    // Supported thumbnail extensions (what Tartube uses)
    private static readonly string[] ThumbnailExtensions = { ".webp", ".jpg", ".jpeg", ".png" };

    public ThumbnailScannerService(MakeItOfflineDbContext dbContext, ILogger? logger = null)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<ThumbnailScanResult> ScanAsync(string downloadsPath, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        var result = new ThumbnailScanResult
        {
            Success = false,
            TotalThumbnailsFound = 0,
            VideosUpdated = 0,
            VideosNotFound = 0
        };

        try
        {
            _logger?.Information("=== Starting Thumbnail Scan ===");
            _logger?.Information("Downloads path: {DownloadsPath}", downloadsPath);

            // Validate directory exists
            if (!Directory.Exists(downloadsPath))
            {
                var error = $"Directory not found: {downloadsPath}";
                _logger?.Error(error);
                result.ErrorMessage = error;
                result.Success = false;
                return result;
            }

            _logger?.Information("✓ Directory exists - scanning for thumbnail files...");

            // Find all thumbnail files
            var thumbnailFiles = new List<string>();
            foreach (var ext in ThumbnailExtensions)
            {
                var files = Directory.GetFiles(downloadsPath, $"*{ext}", SearchOption.AllDirectories);
                thumbnailFiles.AddRange(files);
                _logger?.Information("Found {Count} {Extension} files", files.Length, ext);
            }

            result.TotalThumbnailsFound = thumbnailFiles.Count;
            _logger?.Information("Total thumbnail files found: {Count}", result.TotalThumbnailsFound);

            if (result.TotalThumbnailsFound == 0)
            {
                _logger?.Warning("No thumbnail files found in directory");
                result.Success = true; // Not an error, just no work to do
                return result;
            }

            // Load all videos from database (we need FilePath to match thumbnails)
            _logger?.Information("Loading videos from database...");
            var videos = await _dbContext.Videos
                .Where(v => v.FilePath != null)
                .ToListAsync(cancellationToken);

            _logger?.Information("Loaded {Count} videos with file paths from database", videos.Count);

            // Match thumbnails to videos
            var updateCount = 0;
            var notFoundCount = 0;

            foreach (var thumbnailPath in thumbnailFiles)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger?.Warning("Scan cancelled by user");
                    result.ErrorMessage = "Scan cancelled by user";
                    break;
                }

                // Get thumbnail base name (without extension)
                var thumbnailFileName = Path.GetFileNameWithoutExtension(thumbnailPath);
                var thumbnailDirectory = Path.GetDirectoryName(thumbnailPath);

                // Find matching video file
                // Tartube saves thumbnails with same base name as video file
                var matchingVideo = videos.FirstOrDefault(v =>
                {
                    if (v.FilePath == null)
                        return false;

                    var videoFileName = Path.GetFileNameWithoutExtension(v.FilePath);
                    var videoDirectory = Path.GetDirectoryName(v.FilePath);

                    // Must match base name AND be in same directory
                    return string.Equals(videoFileName, thumbnailFileName, StringComparison.OrdinalIgnoreCase) &&
                           string.Equals(videoDirectory, thumbnailDirectory, StringComparison.OrdinalIgnoreCase);
                });

                if (matchingVideo != null)
                {
                    // Update thumbnail path
                    if (string.IsNullOrEmpty(matchingVideo.ThumbnailUrl) ||
                        !matchingVideo.ThumbnailUrl.Equals(thumbnailPath, StringComparison.OrdinalIgnoreCase))
                    {
                        matchingVideo.ThumbnailUrl = thumbnailPath;
                        updateCount++;

                        // Log EVERY thumbnail match for Splunk tracking
                        _logger?.Information(
                            "Thumbnail matched successfully | VideoId={VideoId} | Title=\"{Title}\" | ThumbnailPath=\"{Path}\" | ChannelId={ChannelId}",
                            matchingVideo.Id,
                            matchingVideo.Title,
                            thumbnailPath,
                            matchingVideo.ChannelId);
                    }
                }
                else
                {
                    notFoundCount++;

                    // Log EVERY unmatched thumbnail for Splunk tracking
                    _logger?.Warning(
                        "Thumbnail NOT matched | ThumbnailPath=\"{ThumbnailPath}\" | FileName=\"{FileName}\"",
                        thumbnailPath,
                        Path.GetFileName(thumbnailPath));
                }
            }

            // Save changes to database
            if (updateCount > 0)
            {
                _logger?.Information("Saving {Count} thumbnail updates to database...", updateCount);
                await _dbContext.SaveChangesAsync(cancellationToken);
                _logger?.Information("✓ Database updated successfully");
            }

            result.VideosUpdated = updateCount;
            result.VideosNotFound = notFoundCount;
            result.Success = true;

            _logger?.Information("=== Thumbnail Scan Complete ===");
            _logger?.Information("Thumbnails found: {TotalFound}", result.TotalThumbnailsFound);
            _logger?.Information("Videos updated: {Updated}", result.VideosUpdated);
            _logger?.Information("Videos not found: {NotFound}", result.VideosNotFound);
        }
        catch (Exception ex)
        {
            _logger?.Error(ex, "Error during thumbnail scan");
            result.ErrorMessage = ex.Message;
            result.Success = false;
        }
        finally
        {
            result.Duration = DateTime.UtcNow - startTime;
            _logger?.Information("Scan duration: {Duration:mm\\:ss}", result.Duration);
        }

        return result;
    }
}
