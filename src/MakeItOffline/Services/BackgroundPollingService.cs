using System;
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
    private readonly AppSettings _settings;
    private bool _isRunning;
    private bool _disposed;

    public BackgroundPollingService(ISubscriptionService subscriptionService, AppSettings settings)
    {
        _subscriptionService = subscriptionService;
        _settings = settings;
        _isRunning = false;
    }

    /// <summary>
    /// Start the background polling service
    /// </summary>
    public void Start()
    {
        if (_isRunning)
            return;

        _isRunning = true;
        
        // Start the timer with the configured interval
        var intervalMs = _settings.SubscriptionPollingIntervalMinutes * 60 * 1000;
        
        // Use a new Timer instead of the field since we're not using IHostedService
        _ = Task.Run(async () =>
        {
            while (_isRunning && !_disposed)
            {
                try
                {
                    await CheckAllSubscriptionsAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error checking subscriptions: {ex.Message}");
                }

                // Wait for the configured interval
                await Task.Delay(intervalMs);
            }
        });

        Console.WriteLine($"Background polling service started (interval: {_settings.SubscriptionPollingIntervalMinutes} minutes)");
    }

    /// <summary>
    /// Stop the background polling service
    /// </summary>
    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        Console.WriteLine("Background polling service stopped");
    }

    /// <summary>
    /// Manually trigger a check of all subscriptions
    /// </summary>
    public async Task CheckAllSubscriptionsAsync()
    {
        try
        {
            Console.WriteLine("Checking all subscriptions for new videos...");
            
            var newVideos = await _subscriptionService.CheckAllSubscriptionsForNewVideosAsync();
            var count = 0;
            foreach (var video in newVideos)
            {
                count++;
            }

            Console.WriteLine($"Found {count} new videos");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to check subscriptions: {ex.Message}");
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
