using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing watch history for a video
/// Tracks playback progress and completion status
/// </summary>
public class WatchHistory
{
    public int Id { get; set; }

    /// <summary>
    /// The video being watched
    /// </summary>
    public required int VideoId { get; set; }
    public Video? Video { get; set; }

    /// <summary>
    /// Last playback position in seconds
    /// </summary>
    public double LastPositionSeconds { get; set; }

    /// <summary>
    /// Percentage of video watched (0-100)
    /// </summary>
    public double PercentComplete { get; set; }

    /// <summary>
    /// When the video was last watched
    /// </summary>
    public DateTime LastWatchedAt { get; set; }

    /// <summary>
    /// When the watch history was first created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Whether the video has been marked as watched (manually or >= 90%)
    /// </summary>
    public bool IsWatched { get; set; }

    /// <summary>
    /// Last playback speed used (e.g., 1.0 = normal, 1.5 = 1.5x speed)
    /// </summary>
    public double LastPlaybackSpeed { get; set; } = 1.0;

    /// <summary>
    /// Total watch time in seconds (accumulated across multiple sessions)
    /// </summary>
    public double TotalWatchTimeSeconds { get; set; }

    /// <summary>
    /// Number of times this video has been played
    /// </summary>
    public int PlayCount { get; set; }
}
