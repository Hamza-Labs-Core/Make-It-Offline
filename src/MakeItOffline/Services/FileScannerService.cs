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
    /// Scan directory for video files and match them to videos in the database
    /// Reports progress via IProgress callback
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
            _logger?.LogInformation("Starting file scan. Path: {Path}", downloadsPath);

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

            // Get all videos that don't have file paths set
            var videosNeedingFiles = await _context.Videos
                .Where(v => string.IsNullOrEmpty(v.FilePath))
                .ToListAsync(cancellationToken);

            result.TotalVideosWithoutPaths = videosNeedingFiles.Count;
            _logger?.LogInformation("Found {Count} videos without file paths", result.TotalVideosWithoutPaths);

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
                Message = "Scanning directory for video files...",
                ProgressPercent = 10
            });

            // Common video extensions
            var videoExtensions = new[] { "*.mp4", "*.webm", "*.mkv", "*.avi", "*.mov", "*.flv", "*.m4v", "*.wmv", "*.3gp", "*.ogv" };

            // Build a list of all video files in the directory and subdirectories
            var allVideoFiles = new List<string>();
            int extensionIndex = 0;
            foreach (var ext in videoExtensions)
            {
                try
                {
                    extensionIndex++;
                    var progressPercent = 10 + (extensionIndex * 10 / videoExtensions.Length);

                    // Report progress for each extension being scanned
                    progress?.Report(new FileScanProgress
                    {
                        Stage = ScanStage.ScanningDirectory,
                        Message = $"Scanning for {ext} files... ({extensionIndex}/{videoExtensions.Length})",
                        ProgressPercent = progressPercent
                    });

                    _logger?.LogDebug("Scanning for {Extension} files ({Index}/{Total})", ext, extensionIndex, videoExtensions.Length);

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
                    _logger?.LogWarning(ex, "Access denied to some directories while scanning {Extension}", ext);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error scanning for {Extension} files", ext);
                }
            }

            result.TotalFilesFound = allVideoFiles.Count;
            _logger?.LogInformation("Found {Count} video files in directory", result.TotalFilesFound);

            if (cancellationToken.IsCancellationRequested)
            {
                result.Success = false;
                result.ErrorMessage = "Cancelled by user";
                return result;
            }

            // Report progress
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.MatchingFiles,
                Message = $"Matching {allVideoFiles.Count} files to {videosNeedingFiles.Count} videos...",
                ProgressPercent = 20,
                TotalItems = videosNeedingFiles.Count
            });

            // Match files to videos
            int matchedCount = 0;
            int processedCount = 0;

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
                    // Skip videos without title
                    if (string.IsNullOrWhiteSpace(video.Title))
                    {
                        matchLog = $"⚠ SKIPPED: Video {video.Id} has no title";
                        continue;
                    }

                    // Try to find a matching file by video title
                    var matchingFile = FindMatchingFile(video.Title, allVideoFiles);

                    if (matchingFile != null)
                    {
                        video.FilePath = matchingFile;
                        video.Status = DownloadStatus.Complete;
                        matchedCount++;

                        var fileInfo = new FileInfo(matchingFile);

                        // Look for thumbnail file with same base name
                        var thumbnailPath = FindThumbnailFile(matchingFile);
                        if (thumbnailPath != null)
                        {
                            video.ThumbnailFilePath = thumbnailPath;
                        }

                        var thumbInfo = thumbnailPath != null ? " 🖼️" : "";
                        var shortTitle = video.Title.Length > 40 ? video.Title.Substring(0, 40) + "..." : video.Title;
                        matchLog = $"✓ MATCHED{thumbInfo}: \"{shortTitle}\" → {Path.GetFileName(matchingFile)} ({fileInfo.Length / 1024 / 1024}MB)";

                        _logger?.LogInformation(
                            "File matched | VideoId={VideoId} | Title=\"{Title}\" | FilePath=\"{Path}\" | ThumbnailPath=\"{ThumbnailPath}\"",
                            video.Id, video.Title, matchingFile, thumbnailPath ?? "(none)");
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

                // Report progress for EVERY match or every 5 videos for detailed feedback
                if (processedCount % 5 == 0 || matchLog?.StartsWith("✓") == true)
                {
                    var percent = 20 + (int)((processedCount / (double)videosNeedingFiles.Count) * 70);
                    progress?.Report(new FileScanProgress
                    {
                        Stage = ScanStage.MatchingFiles,
                        Message = $"Matching... {processedCount}/{videosNeedingFiles.Count} ({matchedCount} matched)",
                        ProgressPercent = percent,
                        ProcessedItems = processedCount,
                        TotalItems = videosNeedingFiles.Count,
                        MatchedCount = matchedCount,
                        LastMatchLog = matchLog
                    });
                }
            }

            result.MatchedVideos = matchedCount;

            if (cancellationToken.IsCancellationRequested)
            {
                result.Success = false;
                result.ErrorMessage = "Cancelled by user";
                return result;
            }

            // Report progress
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.SavingChanges,
                Message = $"Saving {matchedCount} matched videos to database...",
                ProgressPercent = 90
            });

            // Save changes to database
            if (matchedCount > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
                _logger?.LogInformation("Successfully matched and saved {Count} videos", matchedCount);
            }

            result.Success = true;
            result.EndTime = DateTime.UtcNow;

            // Report completion
            progress?.Report(new FileScanProgress
            {
                Stage = ScanStage.Complete,
                Message = $"Scan complete! Matched {matchedCount} videos.",
                ProgressPercent = 100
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

    public TimeSpan Duration => EndTime - StartTime;
}
