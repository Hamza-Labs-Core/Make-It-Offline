using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing a content channel (YouTube channel, etc.)
/// </summary>
public class Channel
{
    public int Id { get; set; }
    public required string Url { get; set; }
    public required string Name { get; set; }
    public string? ChannelId { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public long? SubscriberCount { get; set; }

    // Enhanced file metadata
    public string? ThumbnailFilePath { get; set; }      // Local channel thumbnail file path

    // Subscription settings
    public bool IsSubscribed { get; set; }
    public bool AutoDownload { get; set; }
    public DateTime? LastChecked { get; set; }
    public DateTime CreatedAt { get; set; }

    // Download profile
    public int? DownloadProfileId { get; set; }
    public DownloadProfile? DownloadProfile { get; set; }

    // Relationships
    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<ChannelPlaylist> Playlists { get; set; } = new List<ChannelPlaylist>();
}
