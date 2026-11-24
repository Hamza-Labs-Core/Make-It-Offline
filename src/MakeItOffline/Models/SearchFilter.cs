using System;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Advanced search filter criteria
/// </summary>
public class SearchFilter
{
    /// <summary>
    /// Main search query text
    /// </summary>
    public string Query { get; set; } = string.Empty;

    /// <summary>
    /// Filter by download status
    /// </summary>
    public DownloadStatus? Status { get; set; }

    /// <summary>
    /// Filter by channel ID
    /// </summary>
    public int? ChannelId { get; set; }

    /// <summary>
    /// Filter by uploader name
    /// </summary>
    public string? Uploader { get; set; }

    /// <summary>
    /// Minimum duration in seconds
    /// </summary>
    public int? MinDuration { get; set; }

    /// <summary>
    /// Maximum duration in seconds
    /// </summary>
    public int? MaxDuration { get; set; }

    /// <summary>
    /// Minimum file size in bytes
    /// </summary>
    public long? MinFileSize { get; set; }

    /// <summary>
    /// Maximum file size in bytes
    /// </summary>
    public long? MaxFileSize { get; set; }

    /// <summary>
    /// Download date range start
    /// </summary>
    public DateTime? DownloadedAfter { get; set; }

    /// <summary>
    /// Download date range end
    /// </summary>
    public DateTime? DownloadedBefore { get; set; }

    /// <summary>
    /// Upload date range start
    /// </summary>
    public DateTime? UploadedAfter { get; set; }

    /// <summary>
    /// Upload date range end
    /// </summary>
    public DateTime? UploadedBefore { get; set; }

    /// <summary>
    /// Filter by tags (comma-separated)
    /// </summary>
    public string? Tags { get; set; }

    /// <summary>
    /// Video quality filter (e.g., "1080p", "720p", "4K")
    /// </summary>
    public string? Quality { get; set; }

    /// <summary>
    /// Video format filter (e.g., "mp4", "webm")
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Checks if any advanced filters are active
    /// </summary>
    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(Query) ||
        Status.HasValue ||
        ChannelId.HasValue ||
        !string.IsNullOrWhiteSpace(Uploader) ||
        MinDuration.HasValue ||
        MaxDuration.HasValue ||
        MinFileSize.HasValue ||
        MaxFileSize.HasValue ||
        DownloadedAfter.HasValue ||
        DownloadedBefore.HasValue ||
        UploadedAfter.HasValue ||
        UploadedBefore.HasValue ||
        !string.IsNullOrWhiteSpace(Tags) ||
        !string.IsNullOrWhiteSpace(Quality) ||
        !string.IsNullOrWhiteSpace(Format);

    /// <summary>
    /// Resets all filters to default values
    /// </summary>
    public void Reset()
    {
        Query = string.Empty;
        Status = null;
        ChannelId = null;
        Uploader = null;
        MinDuration = null;
        MaxDuration = null;
        MinFileSize = null;
        MaxFileSize = null;
        DownloadedAfter = null;
        DownloadedBefore = null;
        UploadedAfter = null;
        UploadedBefore = null;
        Tags = null;
        Quality = null;
        Format = null;
    }

    /// <summary>
    /// Creates a deep copy of the filter
    /// </summary>
    public SearchFilter Clone()
    {
        return new SearchFilter
        {
            Query = Query,
            Status = Status,
            ChannelId = ChannelId,
            Uploader = Uploader,
            MinDuration = MinDuration,
            MaxDuration = MaxDuration,
            MinFileSize = MinFileSize,
            MaxFileSize = MaxFileSize,
            DownloadedAfter = DownloadedAfter,
            DownloadedBefore = DownloadedBefore,
            UploadedAfter = UploadedAfter,
            UploadedBefore = UploadedBefore,
            Tags = Tags,
            Quality = Quality,
            Format = Format
        };
    }
}
