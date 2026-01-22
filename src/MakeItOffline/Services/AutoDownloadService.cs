using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for handling auto-download of new videos from subscriptions
/// </summary>
public class AutoDownloadService
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly DownloadService _downloadService;
    private readonly ILoggerService _logger;

    public AutoDownloadService(ISubscriptionService subscriptionService, DownloadService downloadService)
    {
        _logger = LoggerService.ForContext<AutoDownloadService>();
        _subscriptionService = subscriptionService;
        _downloadService = downloadService;
    }

    /// <summary>
    /// Check all subscriptions and queue videos for auto-download
    /// </summary>
    public async Task<int> CheckAndQueueNewVideosAsync()
    {
        var queuedCount = 0;

        try
        {
            // Check all subscriptions for new videos
            var newVideos = await _subscriptionService.CheckAllSubscriptionsForNewVideosAsync();

            // Queue videos using the overload that accepts a collection
            queuedCount = await QueueVideosForAutoDownloadAsync(newVideos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for new videos");
        }

        return queuedCount;
    }

    /// <summary>
    /// Queue already-fetched videos for auto-download (used by BackgroundPollingService to avoid duplicate checks)
    /// </summary>
    public async Task<int> QueueVideosForAutoDownloadAsync(IEnumerable<Video> videos)
    {
        var queuedCount = 0;

        try
        {
            // Queue videos for download from subscriptions with auto-download enabled
            foreach (var video in videos)
            {
                // Check if the video's channel or playlist has auto-download enabled
                var shouldAutoDownload = await ShouldAutoDownloadVideoAsync(video);

                if (shouldAutoDownload)
                {
                    // Create download item
                    var downloadItem = new DownloadItem
                    {
                        Url = video.Url,
                        Title = video.Title,
                        ThumbnailUrl = video.ThumbnailUrl ?? string.Empty,
                        Status = Models.DownloadStatus.Queued
                    };

                    // Queue for download (non-blocking)
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _downloadService.DownloadVideoAsync(downloadItem);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error downloading video: {Title}", video.Title);
                        }
                    });

                    queuedCount++;
                }
            }

            _logger.LogInformation("Queued {Count} videos for auto-download", queuedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error queuing videos for auto-download");
        }

        return queuedCount;
    }

    /// <summary>
    /// Check if a video should be auto-downloaded based on its channel/playlist settings
    /// </summary>
    private async Task<bool> ShouldAutoDownloadVideoAsync(Video video)
    {
        // Check if the video's channel has auto-download enabled
        if (video.ChannelId.HasValue)
        {
            var channel = await _subscriptionService.GetChannelByIdAsync(video.ChannelId.Value);
            if (channel != null && channel.AutoDownload)
            {
                return true;
            }
        }

        // Check if any of the video's playlists have auto-download enabled
        // This would require additional logic to check playlist subscriptions
        // For now, we'll just rely on channel auto-download

        return false;
    }

    /// <summary>
    /// Get statistics about auto-downloaded videos
    /// </summary>
    public async Task<AutoDownloadStats> GetStatsAsync()
    {
        var stats = await _subscriptionService.GetSubscriptionStatsAsync();

        return new AutoDownloadStats
        {
            NewVideosToday = stats.NewVideosToday,
            NewVideosThisWeek = stats.NewVideosThisWeek,
            SubscriptionsWithAutoDownload = stats.SubscribedChannels // Simplified
        };
    }
}

/// <summary>
/// Statistics about auto-download functionality
/// </summary>
public class AutoDownloadStats
{
    public int NewVideosToday { get; set; }
    public int NewVideosThisWeek { get; set; }
    public int SubscriptionsWithAutoDownload { get; set; }
}
