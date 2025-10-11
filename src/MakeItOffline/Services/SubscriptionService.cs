using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service implementation for managing channel and playlist subscriptions
/// </summary>
public class SubscriptionService : ISubscriptionService
{
    private readonly IChannelRepository _channelRepository;
    private readonly IPlaylistRepository _playlistRepository;
    private readonly IVideoRepository _videoRepository;
    private readonly YoutubeDL _ytdl;

    public SubscriptionService(
        IChannelRepository channelRepository,
        IPlaylistRepository playlistRepository,
        IVideoRepository videoRepository,
        AppSettings settings)
    {
        _channelRepository = channelRepository;
        _playlistRepository = playlistRepository;
        _videoRepository = videoRepository;
        
        _ytdl = new YoutubeDL();
        _ytdl.YoutubeDLPath = settings.YtDlpPath;
        _ytdl.FFmpegPath = settings.FFmpegPath;
    }

    #region Channel Operations

    public async Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload = false)
    {
        // Check if already exists
        var existing = await _channelRepository.GetByUrlAsync(url);
        if (existing != null)
        {
            if (!existing.IsSubscribed)
            {
                existing.IsSubscribed = true;
                existing.AutoDownload = autoDownload;
                return await _channelRepository.UpdateAsync(existing);
            }
            return existing;
        }

        // Create new channel
        var channel = new Channel
        {
            Url = url,
            Name = "Loading...", // Will be updated when metadata is fetched
            IsSubscribed = true,
            AutoDownload = autoDownload,
            CreatedAt = DateTime.UtcNow
        };

        channel = await _channelRepository.AddAsync(channel);

        // Fetch metadata in background (don't await to avoid blocking)
        _ = Task.Run(async () =>
        {
            try
            {
                await FetchChannelMetadataAsync(channel);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: Failed to fetch channel metadata for {channel.Url}: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                // Metadata fetch failed, but subscription still created
            }
        });

        return channel;
    }

    public async Task UnsubscribeFromChannelAsync(int channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        if (channel != null)
        {
            channel.IsSubscribed = false;
            channel.AutoDownload = false;
            await _channelRepository.UpdateAsync(channel);
        }
    }

    public async Task<IEnumerable<Channel>> GetAllChannelSubscriptionsAsync()
    {
        return await _channelRepository.GetSubscribedAsync();
    }

    public async Task<Channel?> GetChannelByIdAsync(int channelId)
    {
        return await _channelRepository.GetByIdAsync(channelId);
    }

    public async Task UpdateChannelSettingsAsync(int channelId, bool autoDownload)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        if (channel != null)
        {
            channel.AutoDownload = autoDownload;
            await _channelRepository.UpdateAsync(channel);
        }
    }

    #endregion

    #region Playlist Operations

    public async Task<Playlist> SubscribeToPlaylistAsync(string url, bool autoDownload = false)
    {
        // Check if already exists
        var existing = await _playlistRepository.GetByUrlAsync(url);
        if (existing != null)
        {
            if (!existing.IsSubscribed)
            {
                existing.IsSubscribed = true;
                existing.AutoDownload = autoDownload;
                return await _playlistRepository.UpdateAsync(existing);
            }
            return existing;
        }

        // Create new playlist
        var playlist = new Playlist
        {
            Url = url,
            Name = "Loading...", // Will be updated when metadata is fetched
            IsSubscribed = true,
            AutoDownload = autoDownload,
            CreatedAt = DateTime.UtcNow
        };

        playlist = await _playlistRepository.AddAsync(playlist);

        // Fetch metadata in background (don't await to avoid blocking)
        _ = Task.Run(async () =>
        {
            try
            {
                await FetchPlaylistMetadataAsync(playlist);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: Failed to fetch playlist metadata for {playlist.Url}: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                // Metadata fetch failed, but subscription still created
            }
        });

        return playlist;
    }

    public async Task UnsubscribeFromPlaylistAsync(int playlistId)
    {
        var playlist = await _playlistRepository.GetByIdAsync(playlistId);
        if (playlist != null)
        {
            playlist.IsSubscribed = false;
            playlist.AutoDownload = false;
            await _playlistRepository.UpdateAsync(playlist);
        }
    }

    public async Task<IEnumerable<Playlist>> GetAllPlaylistSubscriptionsAsync()
    {
        return await _playlistRepository.GetSubscribedAsync();
    }

    public async Task<Playlist?> GetPlaylistByIdAsync(int playlistId)
    {
        return await _playlistRepository.GetByIdAsync(playlistId);
    }

    public async Task UpdatePlaylistSettingsAsync(int playlistId, bool autoDownload)
    {
        var playlist = await _playlistRepository.GetByIdAsync(playlistId);
        if (playlist != null)
        {
            playlist.AutoDownload = autoDownload;
            await _playlistRepository.UpdateAsync(playlist);
        }
    }

    #endregion

    #region Metadata Fetching

    public async Task<Channel> FetchChannelMetadataAsync(Channel channel)
    {
        try
        {
            // Fetch channel/playlist metadata (yt-dlp treats channels as playlists)
            var result = await _ytdl.RunVideoDataFetch(channel.Url);

            if (result.Success && result.Data != null)
            {
                var data = result.Data;
                
                // Update channel with metadata
                channel.Name = data.Title ?? data.Uploader ?? channel.Name;
                channel.Description = data.Description;
                channel.ThumbnailUrl = data.Thumbnail;
                channel.ChannelId = data.ChannelID ?? data.UploaderID;
                
                // For channels, yt-dlp might return playlist data
                if (!string.IsNullOrEmpty(data.Channel))
                {
                    channel.Name = data.Channel;
                }
                
                if (data.ChannelFollowerCount.HasValue)
                {
                    channel.SubscriberCount = data.ChannelFollowerCount.Value;
                }

                await _channelRepository.UpdateAsync(channel);
            }
        }
        catch (Exception ex)
        {
            // Log error but don't throw - metadata fetch is best effort
            Console.WriteLine($"ERROR: Failed to fetch channel metadata for {channel.Url}: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }

        return channel;
    }

    public async Task<Playlist> FetchPlaylistMetadataAsync(Playlist playlist)
    {
        try
        {
            // Fetch playlist metadata
            var result = await _ytdl.RunVideoDataFetch(playlist.Url);

            if (result.Success && result.Data != null)
            {
                var data = result.Data;
                
                // Update playlist with metadata
                playlist.Name = data.Title ?? playlist.Name;
                playlist.Description = data.Description;
                playlist.ThumbnailUrl = data.Thumbnail;

                // Link to channel if available
                if (!string.IsNullOrEmpty(data.ChannelID))
                {
                    var channel = await _channelRepository.GetByChannelIdAsync(data.ChannelID);
                    if (channel != null)
                    {
                        playlist.ChannelId = channel.Id;
                    }
                }

                await _playlistRepository.UpdateAsync(playlist);
            }
        }
        catch (Exception ex)
        {
            // Log error but don't throw - metadata fetch is best effort
            Console.WriteLine($"ERROR: Failed to fetch playlist metadata for {playlist.Url}: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }

        return playlist;
    }

    #endregion

    #region Check for New Videos

    public async Task<IEnumerable<Video>> CheckChannelForNewVideosAsync(int channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        if (channel == null)
        {
            return Array.Empty<Video>();
        }

        var newVideos = new List<Video>();

        try
        {
            // TODO: Implement full video detection using yt-dlp RunVideoPlaylistDataFetch
            // Current implementation only updates LastChecked timestamp
            // Full implementation requires:
            // 1. Fetch latest videos from channel using yt-dlp playlist extraction
            // 2. Compare with existing videos in database
            // 3. Add new videos to database
            // 4. Return list of newly detected videos for auto-download processing
            
            // Update last checked time to mark subscription as checked
            channel.LastChecked = DateTime.UtcNow;
            await _channelRepository.UpdateAsync(channel);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: Failed to check channel {channel.Name} (ID: {channelId}) for new videos: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }

        return newVideos;
    }

    public async Task<IEnumerable<Video>> CheckPlaylistForNewVideosAsync(int playlistId)
    {
        var playlist = await _playlistRepository.GetByIdAsync(playlistId);
        if (playlist == null)
        {
            return Array.Empty<Video>();
        }

        var newVideos = new List<Video>();

        try
        {
            // TODO: Implement full video detection using yt-dlp RunVideoPlaylistDataFetch
            // Current implementation only updates LastChecked timestamp
            // Full implementation requires:
            // 1. Fetch latest videos from playlist using yt-dlp playlist extraction
            // 2. Compare with existing videos in database
            // 3. Add new videos to database and link to playlist via PlaylistVideo join table
            // 4. Return list of newly detected videos for auto-download processing
            
            // Update last checked time to mark subscription as checked
            playlist.LastChecked = DateTime.UtcNow;
            await _playlistRepository.UpdateAsync(playlist);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: Failed to check playlist {playlist.Name} (ID: {playlistId}) for new videos: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }

        return newVideos;
    }

    public async Task<IEnumerable<Video>> CheckAllSubscriptionsForNewVideosAsync()
    {
        var allNewVideos = new List<Video>();

        // Check all subscribed channels
        var channels = await _channelRepository.GetSubscribedAsync();
        foreach (var channel in channels)
        {
            var newVideos = await CheckChannelForNewVideosAsync(channel.Id);
            allNewVideos.AddRange(newVideos);
        }

        // Check all subscribed playlists
        var playlists = await _playlistRepository.GetSubscribedAsync();
        foreach (var playlist in playlists)
        {
            var newVideos = await CheckPlaylistForNewVideosAsync(playlist.Id);
            allNewVideos.AddRange(newVideos);
        }

        return allNewVideos;
    }

    #endregion

    #region Statistics

    public async Task<SubscriptionStats> GetSubscriptionStatsAsync()
    {
        var stats = new SubscriptionStats
        {
            TotalChannels = await _channelRepository.GetTotalCountAsync(),
            SubscribedChannels = await _channelRepository.GetSubscribedCountAsync(),
            TotalPlaylists = await _playlistRepository.GetTotalCountAsync(),
            SubscribedPlaylists = await _playlistRepository.GetSubscribedCountAsync()
        };

        // Get new videos today and this week
        var today = DateTime.UtcNow.Date;
        var weekAgo = today.AddDays(-7);

        var allVideos = await _videoRepository.GetAllAsync();
        stats.NewVideosToday = allVideos.Count(v => v.CreatedAt >= today);
        stats.NewVideosThisWeek = allVideos.Count(v => v.CreatedAt >= weekAgo);

        return stats;
    }

    #endregion
}
