using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for WatchHistory operations
/// </summary>
public interface IWatchHistoryRepository
{
    /// <summary>
    /// Get watch history for a specific video
    /// </summary>
    Task<WatchHistory?> GetByVideoIdAsync(int videoId);

    /// <summary>
    /// Get all videos with watch history, ordered by last watched (for "Continue Watching")
    /// </summary>
    /// <param name="includeWatched">Whether to include completed videos</param>
    /// <param name="limit">Maximum number of results</param>
    Task<List<WatchHistory>> GetContinueWatchingAsync(bool includeWatched = false, int limit = 20);

    /// <summary>
    /// Get recently watched videos
    /// </summary>
    /// <param name="days">Number of days to look back</param>
    /// <param name="limit">Maximum number of results</param>
    Task<List<WatchHistory>> GetRecentlyWatchedAsync(int days = 7, int limit = 50);

    /// <summary>
    /// Create or update watch history for a video
    /// </summary>
    Task<WatchHistory> UpsertAsync(WatchHistory watchHistory);

    /// <summary>
    /// Update playback position for a video
    /// </summary>
    /// <param name="videoId">Video ID</param>
    /// <param name="positionSeconds">Current position in seconds</param>
    /// <param name="durationSeconds">Total duration in seconds</param>
    /// <param name="playbackSpeed">Current playback speed</param>
    Task UpdatePositionAsync(int videoId, double positionSeconds, double durationSeconds, double playbackSpeed = 1.0);

    /// <summary>
    /// Mark a video as watched or unwatched
    /// </summary>
    Task SetWatchedAsync(int videoId, bool isWatched);

    /// <summary>
    /// Delete watch history for a video
    /// </summary>
    Task DeleteAsync(int videoId);

    /// <summary>
    /// Get watch statistics (total watch time, video count, etc.)
    /// </summary>
    Task<WatchStatistics> GetStatisticsAsync();
}

/// <summary>
/// Watch statistics DTO
/// </summary>
public class WatchStatistics
{
    public int TotalVideosWatched { get; set; }
    public int TotalVideosInProgress { get; set; }
    public double TotalWatchTimeHours { get; set; }
    public int VideosWatchedThisWeek { get; set; }
    public int VideosWatchedThisMonth { get; set; }
}
