using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing a playlist
/// </summary>
public class Playlist
{
    public int Id { get; set; }
    public required string Url { get; set; }
    public required string Name { get; set; }
    public string? PlaylistId { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }

    // Subscription settings
    public bool IsSubscribed { get; set; }
    public bool AutoDownload { get; set; }
    public DateTime? LastChecked { get; set; }
    public DateTime CreatedAt { get; set; }

    // Download profile
    public int? DownloadProfileId { get; set; }
    public DownloadProfile? DownloadProfile { get; set; }

    // Relationships
    public int? ChannelId { get; set; }
    public Channel? Channel { get; set; }
    public ICollection<PlaylistVideo> PlaylistVideos { get; set; } = new List<PlaylistVideo>();
}
