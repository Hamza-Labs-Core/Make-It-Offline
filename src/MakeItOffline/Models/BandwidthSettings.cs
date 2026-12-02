using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Bandwidth limiting settings for downloads
/// </summary>
public partial class BandwidthSettings : ObservableObject
{
    /// <summary>
    /// Enable bandwidth limiting
    /// </summary>
    [ObservableProperty]
    private bool _limitEnabled;

    /// <summary>
    /// Bandwidth limit in kilobytes per second (KB/s)
    /// Default: 1024 KB/s (1 MB/s)
    /// </summary>
    [ObservableProperty]
    private int _limitKbps = 1024;

    /// <summary>
    /// Enable time-based scheduling for bandwidth limits
    /// </summary>
    [ObservableProperty]
    private bool _scheduleEnabled;

    /// <summary>
    /// Start time for applying bandwidth limit (when schedule is enabled)
    /// </summary>
    [ObservableProperty]
    private TimeSpan _scheduleStart = TimeSpan.Zero;

    /// <summary>
    /// End time for applying bandwidth limit (when schedule is enabled)
    /// </summary>
    [ObservableProperty]
    private TimeSpan _scheduleEnd = TimeSpan.Zero;

    /// <summary>
    /// Build yt-dlp bandwidth limiting options
    /// </summary>
    /// <param name="currentTime">Current time for schedule checking (defaults to DateTime.Now)</param>
    /// <returns>yt-dlp command line options for bandwidth limiting</returns>
    public List<string> ToYtDlpOptions(DateTime? currentTime = null)
    {
        var options = new List<string>();

        if (!LimitEnabled)
        {
            return options;
        }

        // Check if we're within the scheduled window (if scheduling is enabled)
        if (ScheduleEnabled && !IsWithinScheduleWindow(currentTime))
        {
            return options;
        }

        // Apply rate limit using yt-dlp's --limit-rate option
        // Format: number followed by K for KB/s, M for MB/s, etc.
        options.Add("--limit-rate");
        options.Add($"{LimitKbps}K");

        return options;
    }

    /// <summary>
    /// Check if current time is within the scheduled bandwidth limiting window
    /// </summary>
    /// <param name="currentTime">Time to check (defaults to DateTime.Now)</param>
    /// <returns>True if within schedule window or schedule is disabled</returns>
    public bool IsWithinScheduleWindow(DateTime? currentTime = null)
    {
        if (!ScheduleEnabled)
        {
            return true;
        }

        var now = currentTime ?? DateTime.Now;
        var currentTimeOfDay = now.TimeOfDay;

        // Handle schedule that crosses midnight
        if (ScheduleStart > ScheduleEnd)
        {
            // Schedule like 23:00 - 01:00 (11 PM to 1 AM)
            // We're in window if current time is >= start OR <= end
            return currentTimeOfDay >= ScheduleStart || currentTimeOfDay <= ScheduleEnd;
        }
        else
        {
            // Normal schedule like 09:00 - 17:00
            // We're in window if current time is >= start AND <= end
            return currentTimeOfDay >= ScheduleStart && currentTimeOfDay <= ScheduleEnd;
        }
    }

    /// <summary>
    /// Get a user-friendly description of bandwidth settings
    /// </summary>
    public string GetDescription()
    {
        if (!LimitEnabled)
        {
            return "Bandwidth limiting disabled";
        }

        var speedText = FormatSpeed(LimitKbps);

        if (!ScheduleEnabled)
        {
            return $"Limited to {speedText}";
        }

        var startTime = ScheduleStart.ToString(@"hh\:mm");
        var endTime = ScheduleEnd.ToString(@"hh\:mm");
        return $"Limited to {speedText} from {startTime} to {endTime}";
    }

    /// <summary>
    /// Format bandwidth speed for display
    /// </summary>
    /// <param name="kbps">Speed in KB/s</param>
    /// <returns>Formatted string (e.g., "1.0 MB/s" or "512.0 KB/s")</returns>
    private string FormatSpeed(int kbps)
    {
        if (kbps >= 1024)
        {
            var mbps = kbps / 1024.0;
            return $"{mbps:F1} MB/s";
        }
        else
        {
            return $"{kbps:F1} KB/s";
        }
    }

    /// <summary>
    /// Clone these settings
    /// </summary>
    public BandwidthSettings Clone()
    {
        return new BandwidthSettings
        {
            LimitEnabled = LimitEnabled,
            LimitKbps = LimitKbps,
            ScheduleEnabled = ScheduleEnabled,
            ScheduleStart = ScheduleStart,
            ScheduleEnd = ScheduleEnd
        };
    }
}
