using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Schedule type for recurring downloads
/// </summary>
public enum ScheduleType
{
    /// <summary>
    /// One-time download at a specific date/time
    /// </summary>
    Once,

    /// <summary>
    /// Daily recurring download
    /// </summary>
    Daily,

    /// <summary>
    /// Weekly recurring download
    /// </summary>
    Weekly,

    /// <summary>
    /// Monthly recurring download
    /// </summary>
    Monthly,

    /// <summary>
    /// Custom schedule using cron expression
    /// </summary>
    Custom
}

/// <summary>
/// Entity representing a scheduled download task
/// </summary>
public class ScheduledDownload
{
    /// <summary>
    /// Primary key
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// User-friendly name for this scheduled download
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// URL to download (e.g., video URL, channel URL)
    /// Can be null if ChannelId is specified
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Associated channel ID for channel-based schedules
    /// Can be null if URL is specified directly
    /// </summary>
    public int? ChannelId { get; set; }

    /// <summary>
    /// Navigation property for channel relationship
    /// </summary>
    public Channel? Channel { get; set; }

    /// <summary>
    /// Type of schedule (Once, Daily, Weekly, Monthly, Custom)
    /// </summary>
    public ScheduleType ScheduleType { get; set; }

    /// <summary>
    /// Cron expression for custom schedules
    /// Example: "0 2 * * *" for daily at 2 AM
    /// Only used when ScheduleType is Custom
    /// </summary>
    public string? CronExpression { get; set; }

    /// <summary>
    /// Next scheduled run time (UTC)
    /// </summary>
    public DateTime NextRunTime { get; set; }

    /// <summary>
    /// Last time this schedule executed (UTC)
    /// Null if never executed
    /// </summary>
    public DateTime? LastRunTime { get; set; }

    /// <summary>
    /// Whether this scheduled download is enabled
    /// Disabled schedules will not execute
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Download profile to use for quality settings
    /// Null means use default profile
    /// </summary>
    public int? DownloadProfileId { get; set; }

    /// <summary>
    /// Navigation property for download profile relationship
    /// </summary>
    public DownloadProfile? DownloadProfile { get; set; }

    /// <summary>
    /// When this scheduled download was created (UTC)
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this scheduled download was last updated (UTC)
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Check if this schedule is due to run now
    /// </summary>
    public bool IsDue()
    {
        return IsEnabled && DateTime.UtcNow >= NextRunTime;
    }

    /// <summary>
    /// Get a user-friendly description of the schedule
    /// </summary>
    public string GetScheduleDescription()
    {
        return ScheduleType switch
        {
            ScheduleType.Once => $"Once on {NextRunTime:g}",
            ScheduleType.Daily => $"Daily at {NextRunTime:t}",
            ScheduleType.Weekly => $"Weekly on {NextRunTime:dddd} at {NextRunTime:t}",
            ScheduleType.Monthly => $"Monthly on day {NextRunTime.Day} at {NextRunTime:t}",
            ScheduleType.Custom => $"Custom: {CronExpression ?? "Not set"}",
            _ => "Unknown schedule"
        };
    }

    /// <summary>
    /// Validate that the schedule has required fields based on type
    /// </summary>
    public bool IsValid()
    {
        // Must have either URL or ChannelId
        if (string.IsNullOrWhiteSpace(Url) && !ChannelId.HasValue)
            return false;

        // Custom schedules must have cron expression
        if (ScheduleType == ScheduleType.Custom && string.IsNullOrWhiteSpace(CronExpression))
            return false;

        // NextRunTime must be in the future for new schedules
        if (LastRunTime == null && NextRunTime <= DateTime.UtcNow)
            return false;

        return true;
    }
}
