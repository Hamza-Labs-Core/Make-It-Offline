using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing a content channel (YouTube channel, etc.)
/// </summary>
public partial class Channel : ObservableObject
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

    [ObservableProperty]
    private bool _autoDownload;

    public DateTime? LastChecked { get; set; }
    public string? LastCheckError { get; set; }
    public string? VpnRoute { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Number of videos in the library that belong to this channel. Filled in when subscriptions are listed.
    /// </summary>
    [NotMapped]
    public int VideoCount { get; set; }

    [NotMapped]
    public string VpnRouteDisplay => string.IsNullOrWhiteSpace(VpnRoute)
        ? "VPN: Automatic"
        : VpnRoute == "Direct" ? "Direct" : $"VPN: {VpnRoute}";

    // Download profile
    public int? DownloadProfileId { get; set; }
    public DownloadProfile? DownloadProfile { get; set; }

    // Relationships
    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<ChannelPlaylist> Playlists { get; set; } = new List<ChannelPlaylist>();
}
