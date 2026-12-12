using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Background service that periodically checks subscriptions for new videos
/// </summary>
public class BackgroundPollingService : IDisposable
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly AutoDownloadService? _autoDownloadService;
    private readonly AppSettings _settings;
    private readonly ILoggerService _logger;
    private bool _isRunning;
    private bool _disposed;
    private CancellationTokenSource? _cancellationTokenSource;

    public BackgroundPollingService(
        ISubscriptionService subscriptionService,
        AppSettings settings,
        AutoDownloadService? autoDownloadService = null)
    {
        _logger = LoggerService.ForContext<BackgroundPollingService>();
        _subscriptionService = subscriptionService;
        _autoDownloadService = autoDownloadService;
        _settings = settings;
        _isRunning = false;

        _logger.LogInformation("BackgroundPollingService initialized: PollingInterval={IntervalMinutes}min, AutoDownload={AutoDownloadEnabled}",
            settings.SubscriptionPollingIntervalMinutes,
            autoDownloadService != null);
    }

    /// <summary>
    /// Start the background polling service
    /// </summary>
    public void Start()
    {
        if (_isRunning)
            return;

        _isRunning = true;
        _cancellationTokenSource = new CancellationTokenSource();

        // Start the timer with the configured interval
        var intervalMs = _settings.SubscriptionPollingIntervalMinutes * 60 * 1000;

        // Use Task.Run with cancellation token
        _ = Task.Run(async () =>
        {
            while (!_cancellationTokenSource.Token.IsCancellationRequested)
            {
                try
                {
                    await CheckAllSubscriptionsAsync();
                    await Task.Delay(intervalMs, _cancellationTokenSource.Token);
                }
                catch (OperationCanceledException)
                {
                    // Expected when stopping
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error checking subscriptions in background polling");
                }
            }
        }, _cancellationTokenSource.Token);

        _logger.LogInformation("Background polling service started with interval: {IntervalMinutes} minutes", _settings.SubscriptionPollingIntervalMinutes);
    }

    /// <summary>
    /// Stop the background polling service
    /// </summary>
    public void Stop()
    {
        if (!_isRunning)
            return;

        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        _isRunning = false;
        _logger.LogInformation("Background polling service stopped");
    }

    /// <summary>
    /// Manually trigger a check of all subscriptions
    /// </summary>
    public async Task CheckAllSubscriptionsAsync()
    {
        using var activity = new LibraryActivity();
        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("CheckAllSubscriptionsAsync started (background polling)");

        try
        {
            _logger.LogInformation("Background polling: Checking all subscriptions for new videos...");

            var newVideos = await _subscriptionService.CheckAllSubscriptionsForNewVideosAsync();

            // Convert IEnumerable to list to get count and reuse
            var newVideosList = new System.Collections.Generic.List<Models.Data.Video>(newVideos);
            var count = newVideosList.Count;

            // Trigger auto-download for new videos from subscriptions with AutoDownload=true
            var queuedCount = 0;
            if (_autoDownloadService != null && count > 0)
            {
                try
                {
                    // Pass already-fetched videos to avoid duplicate subscription check
                    queuedCount = await _autoDownloadService.QueueVideosForAutoDownloadAsync(newVideosList);
                    _logger.LogInformation("Auto-download: Queued {QueuedCount} videos for download", queuedCount);
                }
                catch (Exception autoDownloadEx)
                {
                    _logger.LogError(autoDownloadEx, "Auto-download failed after polling");
                }
            }

            stopwatch.Stop();

            _logger.LogPerformance("BackgroundPollingCheck", stopwatch.Elapsed, new
            {
                NewVideosFound = count,
                VideosQueued = queuedCount,
                PollingIntervalMinutes = _settings.SubscriptionPollingIntervalMinutes
            });

            _logger.LogInformation("Background polling completed: Found {Count} new videos, queued {QueuedCount} for download in {Duration}s",
                count, queuedCount, stopwatch.Elapsed.TotalSeconds);
            if (count > 0)
                ChannelCheckRunner.RaiseNewVideosFound("your subscriptions", count);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Background polling failed after {Duration}ms", stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    /// <summary>
    /// Get the current polling interval in minutes
    /// </summary>
    public int GetPollingIntervalMinutes()
    {
        return _settings.SubscriptionPollingIntervalMinutes;
    }

    /// <summary>
    /// Update the polling interval (requires restart to take effect)
    /// </summary>
    public void UpdatePollingInterval(int intervalMinutes)
    {
        _settings.SubscriptionPollingIntervalMinutes = intervalMinutes;

        // Restart the service if it's running
        if (_isRunning)
        {
            Stop();
            Start();
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Stop();
    }
}
