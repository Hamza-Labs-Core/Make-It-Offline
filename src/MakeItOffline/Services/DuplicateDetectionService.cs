using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for detecting duplicate videos using multiple strategies
/// </summary>
public class DuplicateDetectionService : IDuplicateDetectionService
{
    private readonly IVideoRepository _videoRepository;
    private readonly IHashService _hashService;
    private readonly ILoggerService _logger;

    // Regex patterns for video ID extraction
    private static readonly Dictionary<string, Regex> VideoIdPatterns = new()
    {
        // YouTube patterns
        ["youtube_watch"] = new Regex(@"(?:youtube\.com/watch\?.*v=|youtu\.be/)([a-zA-Z0-9_-]{11})", RegexOptions.Compiled | RegexOptions.IgnoreCase),
        ["youtube_embed"] = new Regex(@"youtube\.com/embed/([a-zA-Z0-9_-]{11})", RegexOptions.Compiled | RegexOptions.IgnoreCase),
        ["youtube_v"] = new Regex(@"youtube\.com/v/([a-zA-Z0-9_-]{11})", RegexOptions.Compiled | RegexOptions.IgnoreCase),

        // Vimeo patterns
        ["vimeo"] = new Regex(@"vimeo\.com/(?:video/)?(?:channels/[^/]+/)?(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase),

        // Dailymotion patterns
        ["dailymotion"] = new Regex(@"(?:dailymotion\.com/video/|dai\.ly/)([a-zA-Z0-9]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase),
    };

    public DuplicateDetectionService(
        IVideoRepository videoRepository,
        IHashService hashService,
        ILoggerService logger)
    {
        _videoRepository = videoRepository;
        _hashService = hashService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DuplicateCheckResult> CheckForDuplicatesAsync(string url, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = new DuplicateCheckResult
        {
            CheckedUrl = url ?? string.Empty
        };

        if (string.IsNullOrWhiteSpace(url))
        {
            _logger.LogWarning("Duplicate check requested for null or empty URL");
            return result;
        }

        _logger.LogDebug("Checking for duplicates: {Url}", url);

        try
        {
            // Strategy 1: Exact URL match
            await CheckExactUrlMatchAsync(url, result, cancellationToken);

            // Strategy 2: Video ID match (if no exact match found)
            if (!result.HasDuplicates || result.HighestConfidence < 100)
            {
                await CheckVideoIdMatchAsync(url, result, cancellationToken);
            }

            _logger.LogInformation("Duplicate check completed for {Url}: {MatchCount} matches found",
                url, result.Matches.Count);

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Duplicate check cancelled for {Url}", url);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for duplicates: {Url}", url);
            return result;
        }
    }

    /// <inheritdoc />
    public async Task<DuplicateCheckResult> CheckFileHashDuplicatesAsync(string filePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = new DuplicateCheckResult
        {
            CheckedUrl = filePath ?? string.Empty
        };

        if (string.IsNullOrWhiteSpace(filePath))
        {
            _logger.LogWarning("File hash duplicate check requested for null or empty path");
            return result;
        }

        try
        {
            _logger.LogDebug("Calculating hash for file: {FilePath}", filePath);

            var fileHash = await _hashService.CalculateSha256Async(filePath, cancellationToken);

            if (string.IsNullOrWhiteSpace(fileHash))
            {
                _logger.LogWarning("Failed to calculate hash for file: {FilePath}", filePath);
                return result;
            }

            _logger.LogDebug("Hash calculated: {Hash}, checking for matches", fileHash);

            // Get all videos with this hash
            var allVideos = await _videoRepository.GetAllAsync();
            var matchingVideos = allVideos.Where(v => v.FileHash == fileHash).ToList();

            foreach (var video in matchingVideos)
            {
                result.Matches.Add(new DuplicateMatch
                {
                    VideoId = video.Id,
                    VideoTitle = video.Title,
                    VideoUrl = video.Url,
                    MatchType = MatchType.FileHash,
                    Confidence = 100,
                    Details = $"File hash match: {fileHash}"
                });
            }

            _logger.LogInformation("File hash check completed: {MatchCount} matches found", result.Matches.Count);

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("File hash check cancelled for {FilePath}", filePath);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking file hash duplicates: {FilePath}", filePath);
            return result;
        }
    }

    /// <inheritdoc />
    public string? ExtractVideoId(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        foreach (var (platform, pattern) in VideoIdPatterns)
        {
            var match = pattern.Match(url);
            if (match.Success && match.Groups.Count > 1)
            {
                var videoId = match.Groups[1].Value;
                _logger.LogDebug("Extracted video ID '{VideoId}' from {Platform} URL: {Url}",
                    videoId, platform, url);
                return videoId;
            }
        }

        _logger.LogDebug("No video ID pattern matched for URL: {Url}", url);
        return null;
    }

    /// <inheritdoc />
    public int CalculateLevenshteinDistance(string source, string target)
    {
        if (string.IsNullOrEmpty(source))
        {
            return target?.Length ?? 0;
        }

        if (string.IsNullOrEmpty(target))
        {
            return source.Length;
        }

        // Normalize to lowercase for case-insensitive comparison
        source = source.ToLowerInvariant();
        target = target.ToLowerInvariant();

        if (source == target)
        {
            return 0;
        }

        var sourceLength = source.Length;
        var targetLength = target.Length;

        // Use a single-dimensional array for space optimization
        var previousRow = new int[targetLength + 1];
        var currentRow = new int[targetLength + 1];

        // Initialize first row
        for (int j = 0; j <= targetLength; j++)
        {
            previousRow[j] = j;
        }

        // Calculate Levenshtein distance
        for (int i = 1; i <= sourceLength; i++)
        {
            currentRow[0] = i;

            for (int j = 1; j <= targetLength; j++)
            {
                var cost = source[i - 1] == target[j - 1] ? 0 : 1;

                currentRow[j] = Math.Min(
                    Math.Min(
                        currentRow[j - 1] + 1,      // Insertion
                        previousRow[j] + 1          // Deletion
                    ),
                    previousRow[j - 1] + cost       // Substitution
                );
            }

            // Swap rows
            var temp = previousRow;
            previousRow = currentRow;
            currentRow = temp;
        }

        return previousRow[targetLength];
    }

    #region Private Helper Methods

    private async Task CheckExactUrlMatchAsync(
        string url,
        DuplicateCheckResult result,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var existingVideo = await _videoRepository.GetByUrlAsync(url);

        if (existingVideo != null)
        {
            _logger.LogDebug("Exact URL match found: {VideoId} - {Title}",
                existingVideo.Id, existingVideo.Title);

            result.Matches.Add(new DuplicateMatch
            {
                VideoId = existingVideo.Id,
                VideoTitle = existingVideo.Title,
                VideoUrl = existingVideo.Url,
                MatchType = MatchType.UrlExact,
                Confidence = 100,
                Details = "Exact URL match"
            });
        }
    }

    private async Task CheckVideoIdMatchAsync(
        string url,
        DuplicateCheckResult result,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var videoId = ExtractVideoId(url);

        if (string.IsNullOrEmpty(videoId))
        {
            _logger.LogDebug("No video ID extracted from URL: {Url}", url);
            return;
        }

        // Get all videos and check if any contain the same video ID
        var allVideos = await _videoRepository.GetAllAsync();

        foreach (var video in allVideos)
        {
            var existingVideoId = ExtractVideoId(video.Url);

            if (!string.IsNullOrEmpty(existingVideoId) && existingVideoId == videoId)
            {
                // Don't add if already matched by exact URL
                if (result.Matches.Any(m => m.VideoId == video.Id && m.MatchType == MatchType.UrlExact))
                {
                    continue;
                }

                _logger.LogDebug("Video ID match found: {VideoId} - {Title}",
                    video.Id, video.Title);

                result.Matches.Add(new DuplicateMatch
                {
                    VideoId = video.Id,
                    VideoTitle = video.Title,
                    VideoUrl = video.Url,
                    MatchType = MatchType.VideoId,
                    Confidence = 95,
                    Details = $"Matching video ID: {videoId}"
                });
            }
        }
    }

    #endregion
}
