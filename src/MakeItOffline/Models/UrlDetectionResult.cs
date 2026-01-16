using System;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Result of URL detection and parsing from clipboard
/// </summary>
public class UrlDetectionResult
{
    /// <summary>
    /// The original URL detected from clipboard
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Type of URL detected
    /// </summary>
    public UrlType UrlType { get; set; }

    /// <summary>
    /// Normalized URL (cleaned up and standardized)
    /// </summary>
    public string NormalizedUrl { get; set; } = string.Empty;

    /// <summary>
    /// Video ID (for single videos)
    /// </summary>
    public string? VideoId { get; set; }

    /// <summary>
    /// Channel ID (for channels)
    /// </summary>
    public string? ChannelId { get; set; }

    /// <summary>
    /// Channel username (for @username URLs)
    /// </summary>
    public string? ChannelUsername { get; set; }

    /// <summary>
    /// Playlist ID (for playlists)
    /// </summary>
    public string? PlaylistId { get; set; }

    /// <summary>
    /// Timestamp when the URL was detected
    /// </summary>
    public DateTime DetectedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Whether this URL is valid and supported
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Error message if URL is invalid
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Platform/site name (e.g., "YouTube", "Vimeo")
    /// </summary>
    public string Platform { get; set; } = "Unknown";
}

/// <summary>
/// Types of URLs that can be detected
/// </summary>
public enum UrlType
{
    /// <summary>
    /// Unknown or unsupported URL type
    /// </summary>
    Unknown,

    /// <summary>
    /// Single video URL (e.g., youtube.com/watch?v=...)
    /// </summary>
    Video,

    /// <summary>
    /// Channel URL (e.g., youtube.com/channel/... or youtube.com/@username)
    /// </summary>
    Channel,

    /// <summary>
    /// Playlist URL (e.g., youtube.com/playlist?list=...)
    /// </summary>
    Playlist,

    /// <summary>
    /// YouTube Shorts URL (e.g., youtube.com/shorts/...)
    /// </summary>
    Short,

    /// <summary>
    /// Live stream URL
    /// </summary>
    LiveStream
}
