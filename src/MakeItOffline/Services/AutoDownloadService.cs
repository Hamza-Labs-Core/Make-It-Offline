using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for handling auto-download of new videos from subscriptions
/// </summary>
public class AutoDownloadService
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IDownloadQueueManager _downloadQueue;
    private readonly IPlaylistRepository _playlistRepository;
    private readonly ILoggerService _logger;

    public AutoDownloadService(
        ISubscriptionService subscriptionService,
        IDownloadQueueManager downloadQueue,
        IPlaylistRepository playlistRepository)
    {
        _logger = LoggerService.ForContext<AutoDownloadService>();
        _subscriptionService = subscriptionService;
        _downloadQueue = downloadQueue;
        _playlistRepository = playlistRepository;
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
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var video in videos)
            {
                if (seen.Contains(video.Url))
                    continue;

                // A stream that has not ended cannot be downloaded yet: the livestream watcher records it or
                // downloads it once it has finished
                if (video.IsWaitingLivestream)
                {
                    _logger.LogInformation("Not auto-downloading {Url}: it is a livestream ({LiveStatus}), left to the livestream watcher",
                        video.Url, video.LiveStatus);
                    continue;
                }

                var (enabled, route) = await GetDownloadRouteAsync(video);
                if (enabled && seen.Add(video.Url))
                {
                    await _downloadQueue.AddToQueueAsync(video.Url, Models.DownloadPriority.Normal, route);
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
    private async Task<(bool Enabled, string? Route)> GetDownloadRouteAsync(Video video)
    {
        // Check if the video's channel has auto-download enabled
        if (video.ChannelId.HasValue)
        {
            var channel = await _subscriptionService.GetChannelByIdAsync(video.ChannelId.Value);
            if (channel is { IsSubscribed: true, AutoDownload: true })
            {
                return (true, channel.VpnRoute);
            }
        }

        var playlist = await _playlistRepository.GetAutoDownloadPlaylistForVideoAsync(video.Id);
        return (playlist != null, playlist?.VpnRoute);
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
