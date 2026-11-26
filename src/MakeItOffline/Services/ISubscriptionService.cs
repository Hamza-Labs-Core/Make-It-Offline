using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service interface for managing channel and playlist subscriptions
/// </summary>
public interface ISubscriptionService
{
    /// <summary>
    /// Raised when the name or other details of a new subscription have arrived. Not raised on the UI thread.
    /// </summary>
    event EventHandler? DetailsLoaded;

    // Channel subscription operations
    Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload = false);
    Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload, string? vpnRoute);
    Task UnsubscribeFromChannelAsync(int channelId);
    Task<IEnumerable<Channel>> GetAllChannelSubscriptionsAsync();
    Task<IReadOnlyList<Video>> GetChannelVideosAsync(int channelId, int limit);
    Task<Channel?> GetChannelByIdAsync(int channelId);
    Task UpdateChannelSettingsAsync(int channelId, bool autoDownload);

    // Playlist subscription operations
    Task<Playlist> SubscribeToPlaylistAsync(string url, bool autoDownload = false);
    Task<Playlist> SubscribeToPlaylistAsync(string url, bool autoDownload, string? vpnRoute);
    Task UnsubscribeFromPlaylistAsync(int playlistId);
    Task<IEnumerable<Playlist>> GetAllPlaylistSubscriptionsAsync();
    Task<Playlist?> GetPlaylistByIdAsync(int playlistId);
    Task UpdatePlaylistSettingsAsync(int playlistId, bool autoDownload);

    // Metadata fetching
    Task<Channel> FetchChannelMetadataAsync(Channel channel);
    Task<Playlist> FetchPlaylistMetadataAsync(Playlist playlist);

    // Check for new videos
    Task<IEnumerable<Video>> CheckChannelForNewVideosAsync(int channelId);
    Task<ChannelCheckResult> CheckChannelForNewVideosWithDetailsAsync(int channelId);
    /// <summary>
    /// Check channel for new videos with streaming output via callback
    /// </summary>
    Task<ChannelCheckResult> CheckChannelForNewVideosStreamingAsync(int channelId, Action<string> outputCallback);
    Task<IEnumerable<Video>> CheckPlaylistForNewVideosAsync(int playlistId);
    Task<ChannelCheckResult> CheckPlaylistForNewVideosWithDetailsAsync(int playlistId);
    /// <summary>
    /// Check playlist for new videos with streaming output via callback
    /// </summary>
    Task<ChannelCheckResult> CheckPlaylistForNewVideosStreamingAsync(int playlistId, Action<string> outputCallback);
    Task<IEnumerable<Video>> CheckAllSubscriptionsForNewVideosAsync();

    // Statistics
    Task<SubscriptionStats> GetSubscriptionStatsAsync();
}

/// <summary>
/// Statistics about subscriptions
/// </summary>
public class SubscriptionStats
{
    public int TotalChannels { get; set; }
    public int SubscribedChannels { get; set; }
    public int TotalPlaylists { get; set; }
    public int SubscribedPlaylists { get; set; }
    public int NewVideosToday { get; set; }
    public int NewVideosThisWeek { get; set; }
}
