using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for scanning directories and matching video files to database records
/// </summary>
public class FileScannerService
{
    private readonly MakeItOfflineDbContext _context;
    private readonly ILogger<FileScannerService>? _logger;

    public FileScannerService(MakeItOfflineDbContext context, ILogger<FileScannerService>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Scan directory for video files and thumbnails, matching them to videos in the database.
    /// Combines file matching and thumbnail scanning in a single pass.
    /// Reports progress via IProgress callback.
    /// </summary>
    public async Task<FileScanResult> ScanAndMatchFilesAsync(
        string downloadsPath,
        IProgress<FileScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new FileScanResult
        {
            StartTime = DateTime.UtcNow
        };

        try
        {
            _logger?.LogInformation("Starting combined file + thumbnail scan. Path: {Path}", downloadsPath);

            if (!Directory.Exists(downloadsPath))
            {
                var error = $"Directory not found: {downloadsPath}";
                _logger?.LogError(error);
                result.ErrorMessage = error;
                result.Success = false;
                return result;
            }

            // Report initial progress
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.LoadingDatabase,
                Message = "Loading videos from database...",
                ProgressPercent = 0
            });

            // Load ALL videos - we need to check thumbnails for videos with paths too
            var allVideos = await _context.Videos.ToListAsync(cancellationToken);

            bool HasExistingFile(Video video)
            {
                if (string.IsNullOrWhiteSpace(video.FilePath))
                    return false;

                var resolvedPath = VideoPlayerService.ResolveVideoFilePath(video.FilePath, downloadsPath) ?? video.FilePath;
                return File.Exists(resolvedPath);
            }

            // Include videos whose stored FilePath is missing or points to a non-existent file
            // (e.g. moved files or previously-corrupted non-ASCII/Arabic paths) so the scanner can repair them.
            var videosNeedingFiles = allVideos.Where(v => !HasExistingFile(v)).ToList();
            var videosNeedingThumbnails = allVideos.Where(v =>
                HasExistingFile(v) &&
                string.IsNullOrEmpty(v.ThumbnailFilePath)).ToList();

            result.TotalVideosWithoutPaths = videosNeedingFiles.Count;
            result.VideosWithMissingThumbnails = videosNeedingThumbnails.Count;

            _logger?.LogInformation("Found {FileCount} videos with missing or broken file paths, {ThumbCount} videos with existing files but missing thumbnails",
                result.TotalVideosWithoutPaths, videosNeedingThumbnails.Count);

            if (cancellationToken.IsCancellationRequested)
            {
                result.Success = false;
                result.ErrorMessage = "Cancelled by user";
                return result;
            }

            // Report progress
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.ScanningDirectory,
                Message = "Scanning directory for video and thumbnail files...",
                ProgressPercent = 5
            });

            // Common video extensions
            var videoExtensions = new[] { "*.mp4", "*.webm", "*.mkv", "*.avi", "*.mov", "*.flv", "*.m4v", "*.wmv", "*.3gp", "*.ogv" };
            var thumbnailExtensions = new[] { "*.jpg", "*.jpeg", "*.webp", "*.png" };

            // Build lists of all video files and thumbnail files in one pass
            var allVideoFiles = new List<string>();
            var allThumbnailFiles = new List<string>();

            // Scan for video files
            int extensionIndex = 0;
            int totalExtensions = videoExtensions.Length + thumbnailExtensions.Length;

            foreach (var ext in videoExtensions)
            {
                try
                {
                    extensionIndex++;
                    var progressPercent = 5 + (extensionIndex * 10 / totalExtensions);

                    progress?.Report(new FileScanProgress
                    {
                        Stage = ScanStage.ScanningDirectory,
                        Message = $"Scanning for {ext} files...",
                        ProgressPercent = progressPercent
                    });

                    _logger?.LogDebug("Scanning for {Extension} files", ext);
                    var files = Directory.GetFiles(downloadsPath, ext, SearchOption.AllDirectories);
                    allVideoFiles.AddRange(files);
                    _logger?.LogDebug("Found {Count} {Extension} files", files.Length, ext);

                    if (cancellationToken.IsCancellationRequested)
                    {
                        result.Success = false;
                        result.ErrorMessage = "Cancelled by user";
                        return result;
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger?.LogWarning(ex, "Access denied while scanning {Extension}", ext);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error scanning for {Extension} files", ext);
                }
            }

            // Scan for thumbnail files
            foreach (var ext in thumbnailExtensions)
            {
                try
                {
                    extensionIndex++;
                    var progressPercent = 5 + (extensionIndex * 10 / totalExtensions);

                    progress?.Report(new FileScanProgress
                    {
                        Stage = ScanStage.ScanningDirectory,
                        Message = $"Scanning for {ext} thumbnails...",
                        ProgressPercent = progressPercent
                    });

                    _logger?.LogDebug("Scanning for {Extension} thumbnail files", ext);
                    var files = Directory.GetFiles(downloadsPath, ext, SearchOption.AllDirectories);
                    allThumbnailFiles.AddRange(files);
                    _logger?.LogDebug("Found {Count} {Extension} thumbnail files", files.Length, ext);

                    if (cancellationToken.IsCancellationRequested)
                    {
                        result.Success = false;
                        result.ErrorMessage = "Cancelled by user";
                        return result;
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger?.LogWarning(ex, "Access denied while scanning {Extension}", ext);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error scanning for {Extension} files", ext);
                }
            }

            result.TotalFilesFound = allVideoFiles.Count;
            result.TotalThumbnailsFound = allThumbnailFiles.Count;
            _logger?.LogInformation("Found {VideoCount} video files and {ThumbCount} thumbnail files",
                result.TotalFilesFound, result.TotalThumbnailsFound);

            if (cancellationToken.IsCancellationRequested)
            {
                result.Success = false;
                result.ErrorMessage = "Cancelled by user";
                return result;
            }

            // Build thumbnail lookup dictionary for fast matching (by directory + base name)
            var thumbnailLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var thumbPath in allThumbnailFiles)
            {
                var dir = Path.GetDirectoryName(thumbPath) ?? "";
                var baseName = Path.GetFileNameWithoutExtension(thumbPath);
                var key = Path.Combine(dir, baseName);
                // Keep first match (prefer jpg over png etc)
                if (!thumbnailLookup.ContainsKey(key))
                {
                    thumbnailLookup[key] = thumbPath;
                }
            }

            // Phase 1: Match files to videos without paths
            int totalToProcess = videosNeedingFiles.Count + videosNeedingThumbnails.Count;
            int matchedCount = 0;
            int thumbnailsMatched = 0;
            int processedCount = 0;

            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.MatchingFiles,
                Message = $"Matching files and thumbnails to {totalToProcess} videos...",
                ProgressPercent = 15,
                TotalItems = totalToProcess
            });

            foreach (var video in videosNeedingFiles)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Success = false;
                    result.ErrorMessage = "Cancelled by user";
                    return result;
                }

                processedCount++;
                string? matchLog = null;

                try
                {
                    if (string.IsNullOrWhiteSpace(video.Title))
                    {
                        matchLog = $"⚠ SKIPPED: Video {video.Id} has no title";
                        continue;
                    }

                    var matchingFile = FindMatchingFile(video.Title, allVideoFiles);

                    if (matchingFile != null)
                    {
                        var previousPath = video.FilePath;
                        video.FilePath = matchingFile;
                        video.Status = DownloadStatus.Complete;
                        matchedCount++;

                        var fileInfo = new FileInfo(matchingFile);

                        // Look for thumbnail using our pre-built lookup
                        var dir = Path.GetDirectoryName(matchingFile) ?? "";
                        var baseName = Path.GetFileNameWithoutExtension(matchingFile);
                        var lookupKey = Path.Combine(dir, baseName);

                        if (thumbnailLookup.TryGetValue(lookupKey, out var thumbnailPath))
                        {
                            video.ThumbnailFilePath = thumbnailPath;
                            thumbnailsMatched++;
                        }

                        var thumbInfo = !string.IsNullOrEmpty(video.ThumbnailFilePath) ? " 🖼️" : "";
                        var shortTitle = video.Title.Length > 40 ? video.Title.Substring(0, 40) + "..." : video.Title;
                        matchLog = $"✓ MATCHED{thumbInfo}: \"{shortTitle}\" → {Path.GetFileName(matchingFile)} ({fileInfo.Length / 1024 / 1024}MB)";

                        _logger?.LogInformation(
                            "File matched | VideoId={VideoId} | Title=\"{Title}\" | PreviousPath=\"{PreviousPath}\" | FilePath=\"{Path}\" | Thumbnail=\"{Thumb}\"",
                            video.Id, video.Title, previousPath ?? "(none)", matchingFile, video.ThumbnailFilePath ?? "(none)");
                    }
                    else
                    {
                        var shortTitle = video.Title.Length > 50 ? video.Title.Substring(0, 50) + "..." : video.Title;
                        matchLog = $"✗ NOT FOUND: \"{shortTitle}\"";
                    }
                }
                catch (Exception ex)
                {
                    matchLog = $"⚠ ERROR: Video {video.Id} - {ex.Message}";
                    _logger?.LogError(ex, "Error processing video {VideoId}", video.Id);
                }

                if (processedCount % 5 == 0 || matchLog?.StartsWith("✓") == true)
                {
                    var percent = 15 + (int)((processedCount / (double)totalToProcess) * 75);
                    progress?.Report(new FileScanProgress
                    {
                        Stage = ScanStage.MatchingFiles,
                        Message = $"Matching... {processedCount}/{totalToProcess} ({matchedCount} files, {thumbnailsMatched} thumbnails)",
                        ProgressPercent = percent,
                        ProcessedItems = processedCount,
                        TotalItems = totalToProcess,
                        MatchedCount = matchedCount,
                        ThumbnailsFound = thumbnailsMatched,
                        LastMatchLog = matchLog
                    });
                }
            }

            // Phase 2: Find thumbnails for videos that already have paths but missing thumbnails
            foreach (var video in videosNeedingThumbnails)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Success = false;
                    result.ErrorMessage = "Cancelled by user";
                    return result;
                }

                processedCount++;
                string? matchLog = null;

                try
                {
                    var resolvedFilePath = VideoPlayerService.ResolveVideoFilePath(video.FilePath, downloadsPath) ?? video.FilePath!;
                    var dir = Path.GetDirectoryName(resolvedFilePath) ?? "";
                    var baseName = Path.GetFileNameWithoutExtension(resolvedFilePath);
                    var lookupKey = Path.Combine(dir, baseName);

                    if (thumbnailLookup.TryGetValue(lookupKey, out var thumbnailPath))
                    {
                        video.ThumbnailFilePath = thumbnailPath;
                        thumbnailsMatched++;

                        var shortTitle = (video.Title?.Length > 40 ? video.Title.Substring(0, 40) + "..." : video.Title) ?? "Unknown";
                        matchLog = $"🖼️ THUMBNAIL: \"{shortTitle}\" → {Path.GetFileName(thumbnailPath)}";

                        _logger?.LogInformation(
                            "Thumbnail matched | VideoId={VideoId} | Title=\"{Title}\" | Thumbnail=\"{Path}\"",
                            video.Id, video.Title, thumbnailPath);
                    }
                }
                catch (Exception ex)
                {
                    matchLog = $"⚠ ERROR: Video {video.Id} - {ex.Message}";
                    _logger?.LogError(ex, "Error finding thumbnail for video {VideoId}", video.Id);
                }

                if (processedCount % 10 == 0 || matchLog?.StartsWith("🖼️") == true)
                {
                    var percent = 15 + (int)((processedCount / (double)totalToProcess) * 75);
                    progress?.Report(new FileScanProgress
                    {
                        Stage = ScanStage.MatchingFiles,
                        Message = $"Matching thumbnails... {processedCount}/{totalToProcess} ({thumbnailsMatched} thumbnails)",
                        ProgressPercent = percent,
                        ProcessedItems = processedCount,
                        TotalItems = totalToProcess,
                        MatchedCount = matchedCount,
                        ThumbnailsFound = thumbnailsMatched,
                        LastMatchLog = matchLog
                    });
                }
            }

            result.MatchedVideos = matchedCount;
            result.ThumbnailsMatched = thumbnailsMatched;

            if (cancellationToken.IsCancellationRequested)
            {
                result.Success = false;
                result.ErrorMessage = "Cancelled by user";
                return result;
            }

            // Save changes to database
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.SavingChanges,
                Message = $"Saving {matchedCount} files and {thumbnailsMatched} thumbnails to database...",
                ProgressPercent = 92
            });

            if (matchedCount > 0 || thumbnailsMatched > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
                _logger?.LogInformation("Successfully saved {FileCount} file matches and {ThumbCount} thumbnail matches",
                    matchedCount, thumbnailsMatched);
            }

            result.Success = true;
            result.EndTime = DateTime.UtcNow;

            // Report completion
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.Complete,
                Message = $"Scan complete! Matched {matchedCount} files and {thumbnailsMatched} thumbnails.",
                ProgressPercent = 100,
                MatchedCount = matchedCount,
                ThumbnailsFound = thumbnailsMatched
            });

            return result;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during file scan");
            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.EndTime = DateTime.UtcNow;
            return result;
        }
    }

    /// <summary>
    /// Find a video file that matches the given title
    /// Uses fuzzy matching to handle title variations
    /// </summary>
    private string? FindMatchingFile(string title, List<string> videoFiles)
    {
        if (string.IsNullOrWhiteSpace(title))
            return null;

        // Normalize the title for comparison
        var normalizedTitle = NormalizeForMatching(title);

        // Try exact filename match first
        foreach (var file in videoFiles)
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            var normalizedFileName = NormalizeForMatching(fileName);

            if (normalizedFileName.Equals(normalizedTitle, StringComparison.OrdinalIgnoreCase))
            {
                return file;
            }
        }

        // Try fuzzy match - check if title is contained in filename or vice versa
        foreach (var file in videoFiles)
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            var normalizedFileName = NormalizeForMatching(fileName);

            // Check if title is contained in filename (common case: filename is longer)
            if (normalizedFileName.Contains(normalizedTitle, StringComparison.OrdinalIgnoreCase))
            {
                return file;
            }

            // Check if filename is contained in title (less common)
            if (normalizedTitle.Contains(normalizedFileName, StringComparison.OrdinalIgnoreCase))
            {
                return file;
            }
        }

        return null;
    }


    /// <summary>
    /// Finds a thumbnail file for the given video file.
    /// Looks for files with same base name and common image extensions.
    /// </summary>
    private string? FindThumbnailFile(string videoFilePath)
    {
        if (string.IsNullOrEmpty(videoFilePath))
            return null;

        var directory = Path.GetDirectoryName(videoFilePath);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            return null;

        var baseName = Path.GetFileNameWithoutExtension(videoFilePath);
        var thumbnailExtensions = new[] { ".jpg", ".jpeg", ".webp", ".png" };

        // Look in same directory
        foreach (var ext in thumbnailExtensions)
        {
            var thumbnailPath = Path.Combine(directory, baseName + ext);
            if (File.Exists(thumbnailPath))
            {
                return thumbnailPath;
            }
        }

        // Look in .thumbs subdirectory
        var thumbsDir = Path.Combine(directory, ".thumbs");
        if (Directory.Exists(thumbsDir))
        {
            foreach (var ext in thumbnailExtensions)
            {
                var thumbnailPath = Path.Combine(thumbsDir, baseName + ext);
                if (File.Exists(thumbnailPath))
                {
                    return thumbnailPath;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Normalize string for matching by removing special characters and extra whitespace
    /// </summary>
    private string NormalizeForMatching(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Remove common special characters that might differ between title and filename
        var normalized = input
            .Replace(":", "")
            .Replace("?", "")
            .Replace("!", "")
            .Replace("/", "")
            .Replace("\\", "")
            .Replace("|", "")
            .Replace("*", "")
            .Replace("\"", "")
            .Replace("<", "")
            .Replace(">", "")
            .Replace("'", "")
            .Replace("\u2019", "") // Right single quotation mark
            .Replace("\u201C", "") // Left double quotation mark
            .Replace("\u201D", "") // Right double quotation mark
            .Replace("\u2013", "-") // En dash
            .Replace("\u2014", "-") // Em dash
            .Trim();

        // Collapse multiple spaces into one
        while (normalized.Contains("  "))
        {
            normalized = normalized.Replace("  ", " ");
        }

        return normalized;
    }
}

/// <summary>
/// Progress information for file scanning operation
/// </summary>
public class FileScanProgress
{
    public ScanStage Stage { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ProgressPercent { get; set; }
    public int ProcessedItems { get; set; }
    public int TotalItems { get; set; }
    public int MatchedCount { get; set; }
    public string? LastMatchLog { get; set; }
    public string? CurrentDirectory { get; set; }
    public int FilesScanned { get; set; }
    public int ThumbnailsFound { get; set; }
}

/// <summary>
/// Stages of the file scanning process
/// </summary>
public enum ScanStage
{
    LoadingDatabase,
    ScanningDirectory,
    MatchingFiles,
    SavingChanges,
    Complete
}

/// <summary>
/// Result of a file scanning operation
/// </summary>
public class FileScanResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int TotalVideosWithoutPaths { get; set; }
    public int TotalFilesFound { get; set; }
    public int MatchedVideos { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    // Thumbnail scan results (combined)
    public int TotalThumbnailsFound { get; set; }
    public int ThumbnailsMatched { get; set; }
    public int VideosWithMissingThumbnails { get; set; }

    public TimeSpan Duration => EndTime - StartTime;
}
