using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing a video in the library
/// </summary>
public class Video
{
    public int Id { get; set; }
    public required string Url { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? FilePath { get; set; }
    public string? PartialFilePath { get; set; }  // Path to .part file for resume capability
    public long? FileSizeBytes { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? Format { get; set; }
    public string? Quality { get; set; }

    // Enhanced file metadata paths
    public string? ThumbnailFilePath { get; set; }      // Local thumbnail file path (.webp, .jpg in .thumbs)
    public string? InfoJsonPath { get; set; }           // Path to .info.json file (yt-dlp metadata)
    public string? FileHash { get; set; }               // SHA256 hash of video file for duplicate detection

    /// <summary>
    /// Returns the best available thumbnail path (local file takes priority over URL)
    /// </summary>
    public string? ThumbnailDisplay => !string.IsNullOrEmpty(ThumbnailFilePath) ? ThumbnailFilePath : ThumbnailUrl;

    // Metadata
    public string? Uploader { get; set; }
    public DateTime? UploadDate { get; set; }
    public long? ViewCount { get; set; }
    public long? LikeCount { get; set; }

    // Download tracking
    public DownloadStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DownloadedAt { get; set; }
    public string? ErrorMessage { get; set; }

    // Livestreams: what the last check or the livestream watcher saw
    public VideoLiveStatus LiveStatus { get; set; }
    /// <summary>When an upcoming stream is scheduled to start (UTC).</summary>
    public DateTime? LiveStartsAt { get; set; }
    /// <summary>When <see cref="LiveStatus"/> last changed (UTC).</summary>
    public DateTime? LiveStatusChangedAt { get; set; }
    public LiveRecordingState LiveRecording { get; set; }

    /// <summary>"Upcoming · starts Tue 18:00", "● Live" or "Was live"; null for an ordinary video.</summary>
    [NotMapped]
    public string? LiveBadge => Services.LiveStatusText.Badge(LiveStatus, LiveStartsAt);

    /// <summary>An upcoming or live stream, which a normal download cannot save yet.</summary>
    [NotMapped]
    public bool IsWaitingLivestream => LiveStatus is VideoLiveStatus.Upcoming or VideoLiveStatus.Live;

    // Favorites
    public bool IsFavorite { get; set; } = false;
    public DateTime? FavoriteChangedAt { get; set; }

    // Archive status
    public bool IsArchived { get; set; } = false;
    public DateTime? ArchivedAt { get; set; }
    public string? ArchivePath { get; set; }

    // Download profile
    public int? DownloadProfileId { get; set; }
    public DownloadProfile? DownloadProfile { get; set; }

    // Relationships
    public int? ChannelId { get; set; }
    public Channel? Channel { get; set; }
    public int? FolderId { get; set; }
    public Folder? Folder { get; set; }
    public ICollection<PlaylistVideo> PlaylistVideos { get; set; } = new List<PlaylistVideo>();
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
    public ICollection<SubtitleFile> SubtitleFiles { get; set; } = new List<SubtitleFile>();
    public ICollection<Collection> Collections { get; set; } = new List<Collection>();

    /// <summary>
    /// Whether the video is marked watched. Shown in the Library; kept in <see cref="WatchHistory"/>, not in this table.
    /// </summary>
    [NotMapped]
    public bool IsWatched { get; set; }

    /// <summary>
    /// How much of the video was played (0-100). Shown in the Library; kept in <see cref="WatchHistory"/>.
    /// </summary>
    [NotMapped]
    public double WatchPercent { get; set; }

    /// <summary>Started but not finished: shown as a progress bar.</summary>
    public bool IsPartlyWatched => !IsWatched && WatchPercent > 0 && WatchPercent < 90;
}

/// <summary>
/// Download status enum for database entities
/// </summary>
public enum DownloadStatus
{
    Queued,
    Downloading,
    Complete,
    Failed,
    Cancelled,
    Paused
}
