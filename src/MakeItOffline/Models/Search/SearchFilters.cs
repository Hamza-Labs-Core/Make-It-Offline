using System;
using System.Collections.Generic;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Models.Search;

/// <summary>
/// Search filters for narrowing down search results
/// </summary>
public class SearchFilters
{
    /// <summary>
    /// Filter by upload date range (start)
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Filter by upload date range (end)
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Filter by minimum video duration
    /// </summary>
    public TimeSpan? MinDuration { get; set; }

    /// <summary>
    /// Filter by maximum video duration
    /// </summary>
    public TimeSpan? MaxDuration { get; set; }

    /// <summary>
    /// Filter by minimum file size in bytes
    /// </summary>
    public long? MinFileSize { get; set; }

    /// <summary>
    /// Filter by maximum file size in bytes
    /// </summary>
    public long? MaxFileSize { get; set; }

    /// <summary>
    /// Filter by download statuses
    /// </summary>
    public IEnumerable<Data.DownloadStatus>? Statuses { get; set; }

    /// <summary>
    /// Filter by channel IDs
    /// </summary>
    public IEnumerable<int>? ChannelIds { get; set; }

    /// <summary>
    /// Filter by tag names
    /// </summary>
    public IEnumerable<string>? Tags { get; set; }

    /// <summary>
    /// Filter by video quality (e.g., "1080p", "720p")
    /// </summary>
    public string? Quality { get; set; }

    /// <summary>
    /// Filter by format (e.g., "mp4", "webm")
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Only show videos with files on disk
    /// </summary>
    public bool? HasFile { get; set; }

    /// <summary>
    /// Filter by watched status (if implementing watch tracking)
    /// </summary>
    public bool? IsWatched { get; set; }
}