using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service implementation for managing channel and playlist subscriptions
/// </summary>
public class SubscriptionService : ISubscriptionService
{
    private readonly IChannelRepository _channelRepository;
    private readonly IPlaylistRepository _playlistRepository;
    private readonly IVideoRepository _videoRepository;
    private readonly IYtDlpRunner _ytdl;
    private readonly ILoggerService _logger;
    private readonly HttpClient _httpClient;
    private readonly string _downloadFolder;

    /// <summary>
    /// Maximum number of videos to fetch when checking a channel for new videos
    /// </summary>
    private const int MaxVideosToCheck = 200;

    public SubscriptionService(
        IChannelRepository channelRepository,
        IPlaylistRepository playlistRepository,
        IVideoRepository videoRepository,
        AppSettings settings)
        : this(channelRepository, playlistRepository, videoRepository, settings, ytDlpRunner: null)
    {
    }

    internal SubscriptionService(
        IChannelRepository channelRepository,
        IPlaylistRepository playlistRepository,
        IVideoRepository videoRepository,
        AppSettings settings,
        IYtDlpRunner? ytDlpRunner)
    {
        _logger = LoggerService.ForContext<SubscriptionService>();
        _channelRepository = channelRepository;
        _playlistRepository = playlistRepository;
        _videoRepository = videoRepository;
        _downloadFolder = settings.DownloadFolder;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        _ytdl = ytDlpRunner ?? new YoutubeDlRunner();
        _ytdl.YoutubeDLPath = settings.YtDlpPath;
        _ytdl.FFmpegPath = settings.FFmpegPath;

        _logger.LogInformation("SubscriptionService initialized: YtDlpPath={YtDlpPath}, FFmpegPath={FFmpegPath}",
            settings.YtDlpPath, settings.FFmpegPath);
    }

    /// <summary>
    /// Creates options for fetching channel/playlist videos
    /// </summary>
    private static OptionSet CreateFetchOptions(int maxVideos = MaxVideosToCheck)
    {
        return new OptionSet
        {
            // Fetch up to maxVideos entries (fetches multiple pages)
            PlaylistEnd = maxVideos,
            // Use Android player client to bypass YouTube's n-parameter JavaScript challenge
            ExtractorArgs = "youtube:player_client=android,web"
            // Note: We don't use FlatPlaylist because we need full metadata
            // (title, description, thumbnail, duration) for new videos
        };
    }

    #region Channel Operations

    public async Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload = false)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("SubscribeToChannelAsync started: URL={Url}, AutoDownload={AutoDownload}", url, autoDownload);

        try
        {
            // Check if already exists
            var existing = await _channelRepository.GetByUrlAsync(url);
            if (existing != null)
            {
                if (!existing.IsSubscribed)
                {
                    _logger.LogInformation("Re-subscribing to existing channel: Name={Name}, ChannelId={ChannelId}",
                        existing.Name, existing.Id);
                    existing.IsSubscribed = true;
                    existing.AutoDownload = autoDownload;
                    var updated = await _channelRepository.UpdateAsync(existing);

                    stopwatch.Stop();
                    _logger.LogPerformance("SubscribeToChannel", stopwatch.Elapsed, new
                    {
                        Url = url,
                        ChannelId = existing.Id,
                        ChannelName = existing.Name,
                        AutoDownload = autoDownload,
                        IsNewSubscription = false
                    });

                    return updated;
                }

                _logger.LogInformation("Channel already subscribed: Name={Name}, ChannelId={ChannelId}",
                    existing.Name, existing.Id);
                return existing;
            }

            // Create new channel
            _logger.LogInformation("Creating new channel subscription: URL={Url}, AutoDownload={AutoDownload}",
                url, autoDownload);

            var channel = new Channel
            {
                Url = url,
                Name = "Loading...", // Will be updated when metadata is fetched
                IsSubscribed = true,
                AutoDownload = autoDownload,
                CreatedAt = DateTime.UtcNow
            };

            channel = await _channelRepository.AddAsync(channel);
            _logger.LogDebug("Channel added to database: ChannelId={ChannelId}", channel.Id);

            stopwatch.Stop();
            _logger.LogPerformance("SubscribeToChannel", stopwatch.Elapsed, new
            {
                Url = url,
                ChannelId = channel.Id,
                AutoDownload = autoDownload,
                IsNewSubscription = true
            });

            _logger.LogInformation("Channel subscription created: ChannelId={ChannelId}, Duration={Duration}ms",
                channel.Id, stopwatch.ElapsedMilliseconds);

            // Fetch metadata in background (don't await to avoid blocking)
            _ = Task.Run(async () =>
            {
                try
                {
                    await FetchChannelMetadataAsync(channel);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to fetch channel metadata for URL: {Url}", channel.Url);
                    // Metadata fetch failed, but subscription still created
                }
            });

            return channel;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to subscribe to channel: URL={Url}, Duration={Duration}ms",
                url, stopwatch.ElapsedMilliseconds);
            throw;
        }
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
                _logger.LogError(ex, "Failed to fetch playlist metadata for URL: {Url}", playlist.Url);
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
            var result = await _ytdl.RunVideoDataFetchAsync(channel.Url);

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
            _logger.LogError(ex, "Failed to fetch channel metadata for URL: {Url}", channel.Url);
        }

        return channel;
    }

    public async Task<Playlist> FetchPlaylistMetadataAsync(Playlist playlist)
    {
        try
        {
            // Fetch playlist metadata
            var result = await _ytdl.RunVideoDataFetchAsync(playlist.Url);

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
            _logger.LogError(ex, "Failed to fetch playlist metadata for URL: {Url}", playlist.Url);
        }

        return playlist;
    }

    #endregion

    #region Check for New Videos

    public async Task<IEnumerable<Video>> CheckChannelForNewVideosAsync(int channelId)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogDebug("CheckChannelForNewVideosAsync started: ChannelId={ChannelId}", channelId);

        var channel = await _channelRepository.GetByIdAsync(channelId);
        if (channel == null)
        {
            _logger.LogWarning("Channel not found: ChannelId={ChannelId}", channelId);
            return Array.Empty<Video>();
        }

        _logger.LogInformation("Checking channel for new videos: Name={Name}, ChannelId={ChannelId}, URL={Url}",
            channel.Name, channelId, channel.Url);

        var newVideos = new List<Video>();
        var addedCount = 0;

        try
        {
            // Fetch latest videos from channel using yt-dlp data fetch
            // Use options to fetch more than the first page
            var options = CreateFetchOptions();
            var result = await _ytdl.RunVideoDataFetchAsync(channel.Url, overrideOptions: options);
            _logger.LogDebug("yt-dlp fetch completed for channel: ChannelId={ChannelId}, Success={Success}",
                channelId, result.Success);

            if (result.Success && result.Data != null)
            {
                // Check if this is a playlist/channel result with entries
                var entries = result.Data.Entries;
                if (entries == null || entries.Count() == 0)
                {
                    // Single video result, skip
                    _logger.LogInformation("Channel {ChannelName} returned single video, not a playlist", channel.Name);
                }
                else
                {
                    // Process each video entry from the channel
                    foreach (var entry in entries.Take(MaxVideosToCheck))
                    {
                        if (string.IsNullOrEmpty(entry.ID))
                            continue;

                        // Videos that are known but not downloaded yet are still reported as found
                        var isDownloaded = await _videoRepository.IsDownloadedByVideoIdAsync(entry.ID);

                        if (!isDownloaded)
                        {
                            var (video, isNew) = await GetOrAddChannelVideoAsync(entry, channel, downloadThumbnail: false);
                            if (isNew)
                            {
                                addedCount++;
                            }

                            if (newVideos.All(v => v.Id != video.Id))
                            {
                                newVideos.Add(video);
                            }
                        }
                    }
                }
            }

            // Update last checked time
            channel.LastChecked = DateTime.UtcNow;
            await _channelRepository.UpdateAsync(channel);

            stopwatch.Stop();

            _logger.LogPerformance("CheckChannelForNewVideos", stopwatch.Elapsed, new
            {
                ChannelId = channelId,
                ChannelName = channel.Name,
                NewVideosFound = newVideos.Count,
                VideosAdded = addedCount,
                TotalEntriesProcessed = result.Data?.Entries?.Count() ?? 0
            });

            _logger.LogInformation("Checked channel {ChannelName} - found {Count} videos to download ({AddedCount} added to library) in {Duration}s",
                channel.Name, newVideos.Count, addedCount, stopwatch.Elapsed.TotalSeconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to check channel {ChannelName} (ID: {ChannelId}) for new videos after {Duration}ms",
                channel.Name, channelId, stopwatch.ElapsedMilliseconds);
        }

        return newVideos;
    }

    public async Task<ChannelCheckResult> CheckChannelForNewVideosWithDetailsAsync(int channelId)
    {
        var result = new ChannelCheckResult();
        var stopwatch = Stopwatch.StartNew();

        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Starting channel check for ID: {channelId}");

        var channel = await _channelRepository.GetByIdAsync(channelId);
        if (channel == null)
        {
            result.Success = false;
            result.ErrorMessage = $"Channel not found: ID {channelId}";
            result.ToolOutput.Add($"[ERROR] Channel not found: ID {channelId}");
            return result;
        }

        result.ChannelName = channel.Name;
        result.Url = channel.Url;
        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Channel: {channel.Name}");
        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] URL: {channel.Url}");
        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Running yt-dlp data fetch (up to {MaxVideosToCheck} videos)...");

        try
        {
            // Fetch latest videos from channel using yt-dlp data fetch
            // Use options to fetch more than the first page
            var options = CreateFetchOptions();
            var fetchResult = await _ytdl.RunVideoDataFetchAsync(channel.Url, overrideOptions: options);

            // Log yt-dlp output
            if (fetchResult.ErrorOutput != null && fetchResult.ErrorOutput.Length > 0)
            {
                result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] yt-dlp stderr:");
                foreach (var line in fetchResult.ErrorOutput)
                {
                    result.ToolOutput.Add($"  {line}");
                }
            }

            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] yt-dlp result: Success={fetchResult.Success}");

            if (!fetchResult.Success)
            {
                result.Success = false;
                result.ErrorMessage = string.Join(Environment.NewLine, fetchResult.ErrorOutput ?? Array.Empty<string>());
                result.ToolOutput.Add($"[ERROR] yt-dlp fetch failed");
                return result;
            }

            if (fetchResult.Data == null)
            {
                result.Success = false;
                result.ErrorMessage = "yt-dlp returned no data";
                result.ToolOutput.Add($"[ERROR] yt-dlp returned null data");
                return result;
            }

            // Log data info
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Data type: {fetchResult.Data.ResultType}");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Data ID: {fetchResult.Data.ID}");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Data title: {fetchResult.Data.Title}");

            // Check if this is a playlist/channel result with entries
            var entries = fetchResult.Data.Entries;
            if (entries == null || !entries.Any())
            {
                result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] No entries found in result (single video or empty channel)");
                result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Entry count in response: {fetchResult.Data.Entries?.Count() ?? 0}");
                result.Success = true;
                return result;
            }

            var entryList = entries.ToList();
            result.TotalEntriesFound = entryList.Count;
            var totalToProcess = Math.Min(entryList.Count, MaxVideosToCheck);
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Total entries found: {entryList.Count}");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Processing {totalToProcess} videos...");

            // Process each video entry from the channel
            int processed = 0;
            foreach (var entry in entryList.Take(MaxVideosToCheck))
            {
                processed++;
                if (string.IsNullOrEmpty(entry.ID))
                {
                    result.ToolOutput.Add($"  [{processed}/{totalToProcess}] Skipped: no ID");
                    continue;
                }

                // Check if video is already DOWNLOADED (not just in database)
                var isDownloaded = await _videoRepository.IsDownloadedByVideoIdAsync(entry.ID);

                if (isDownloaded)
                {
                    result.ExistingVideosSkipped++;
                    result.ToolOutput.Add($"  [{processed}/{totalToProcess}] Downloaded: {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                    continue;
                }

                var (video, isNew) = await GetOrAddChannelVideoAsync(entry, channel, downloadThumbnail: true);
                if (result.NewVideos.All(v => v.Id != video.Id))
                {
                    result.NewVideos.Add(video);
                }

                var label = isNew ? "NEW" : "KNOWN";
                var thumbStatus = video.ThumbnailFilePath != null ? "📷" : "";
                result.ToolOutput.Add($"  [{processed}/{totalToProcess}] {label}{thumbStatus}: {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
            }

            // Update last checked time
            channel.LastChecked = DateTime.UtcNow;
            await _channelRepository.UpdateAsync(channel);

            stopwatch.Stop();
            result.Success = true;
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Completed in {stopwatch.Elapsed.TotalSeconds:F1}s");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Summary: {result.NewVideos.Count} new, {result.ExistingVideosSkipped} existing, {result.TotalEntriesFound} total");

            _logger.LogInformation("Checked channel {ChannelName} with details - found {Count} new videos",
                channel.Name, result.NewVideos.Count);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.ToolOutput.Add($"[ERROR] Exception: {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException != null)
            {
                result.ToolOutput.Add($"[ERROR] Inner: {ex.InnerException.Message}");
            }
            _logger.LogError(ex, "Failed to check channel {ChannelName} for new videos with details", channel?.Name);
        }

        return result;
    }

    public async Task<ChannelCheckResult> CheckChannelForNewVideosStreamingAsync(int channelId, Action<string> output)
    {
        var result = new ChannelCheckResult();
        var stopwatch = Stopwatch.StartNew();

        void Log(string msg) { output(msg); result.ToolOutput.Add(msg); }

        Log($"[{DateTime.Now:HH:mm:ss}] Starting channel check for ID: {channelId}");

        var channel = await _channelRepository.GetByIdAsync(channelId);
        if (channel == null)
        {
            result.Success = false;
            result.ErrorMessage = $"Channel not found: ID {channelId}";
            Log($"[ERROR] Channel not found: ID {channelId}");
            return result;
        }

        result.ChannelName = channel.Name;
        result.Url = channel.Url;
        Log($"[{DateTime.Now:HH:mm:ss}] Channel: {channel.Name}");
        Log($"[{DateTime.Now:HH:mm:ss}] URL: {channel.Url}");
        Log($"[{DateTime.Now:HH:mm:ss}] Running yt-dlp data fetch (up to {MaxVideosToCheck} videos)...");

        try
        {
            var options = CreateFetchOptions();
            var fetchResult = await _ytdl.RunVideoDataFetchAsync(channel.Url, overrideOptions: options);

            if (fetchResult.ErrorOutput != null && fetchResult.ErrorOutput.Length > 0)
            {
                Log($"[{DateTime.Now:HH:mm:ss}] yt-dlp stderr:");
                foreach (var line in fetchResult.ErrorOutput)
                {
                    Log($"  {line}");
                }
            }

            Log($"[{DateTime.Now:HH:mm:ss}] yt-dlp result: Success={fetchResult.Success}");

            if (!fetchResult.Success)
            {
                result.Success = false;
                result.ErrorMessage = string.Join(Environment.NewLine, fetchResult.ErrorOutput ?? Array.Empty<string>());
                Log($"[ERROR] yt-dlp fetch failed");
                return result;
            }

            if (fetchResult.Data == null)
            {
                result.Success = false;
                result.ErrorMessage = "yt-dlp returned no data";
                Log($"[ERROR] yt-dlp returned null data");
                return result;
            }

            Log($"[{DateTime.Now:HH:mm:ss}] Data type: {fetchResult.Data.ResultType}");
            Log($"[{DateTime.Now:HH:mm:ss}] Data ID: {fetchResult.Data.ID}");
            Log($"[{DateTime.Now:HH:mm:ss}] Data title: {fetchResult.Data.Title}");

            var entries = fetchResult.Data.Entries;
            if (entries == null || !entries.Any())
            {
                Log($"[{DateTime.Now:HH:mm:ss}] No entries found in result (single video or empty channel)");
                result.Success = true;
                return result;
            }

            var entryList = entries.ToList();
            result.TotalEntriesFound = entryList.Count;
            var totalToProcess = Math.Min(entryList.Count, MaxVideosToCheck);
            Log($"[{DateTime.Now:HH:mm:ss}] Total entries found: {entryList.Count}");
            Log($"[{DateTime.Now:HH:mm:ss}] Processing {totalToProcess} videos...");

            int processed = 0;
            foreach (var entry in entryList.Take(MaxVideosToCheck))
            {
                processed++;
                if (string.IsNullOrEmpty(entry.ID))
                {
                    Log($"  [{processed}/{totalToProcess}] Skipped: no ID");
                    continue;
                }

                var isDownloaded = await _videoRepository.IsDownloadedByVideoIdAsync(entry.ID);

                if (isDownloaded)
                {
                    result.ExistingVideosSkipped++;
                    Log($"  [{processed}/{totalToProcess}] Downloaded: {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                    continue;
                }

                var (video, isNew) = await GetOrAddChannelVideoAsync(entry, channel, downloadThumbnail: true);
                if (result.NewVideos.All(v => v.Id != video.Id))
                {
                    result.NewVideos.Add(video);
                }

                var label = isNew ? "NEW" : "KNOWN";
                var thumbStatus = video.ThumbnailFilePath != null ? "📷" : "";
                Log($"  [{processed}/{totalToProcess}] {label}{thumbStatus}: {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
            }

            channel.LastChecked = DateTime.UtcNow;
            await _channelRepository.UpdateAsync(channel);

            stopwatch.Stop();
            result.Success = true;
            Log($"[{DateTime.Now:HH:mm:ss}] Completed in {stopwatch.Elapsed.TotalSeconds:F1}s");
            Log($"[{DateTime.Now:HH:mm:ss}] Summary: {result.NewVideos.Count} new, {result.ExistingVideosSkipped} downloaded, {result.TotalEntriesFound} total");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Success = false;
            result.ErrorMessage = ex.Message;
            Log($"[ERROR] Exception: {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Log($"[ERROR] Inner: {ex.InnerException.Message}");
            }
            _logger.LogError(ex, "Failed to check channel {ChannelName} for new videos streaming", channel?.Name);
        }

        return result;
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
            // Fetch latest videos from playlist using yt-dlp data fetch
            // Use options to fetch more than the first page
            var options = CreateFetchOptions();
            var result = await _ytdl.RunVideoDataFetchAsync(playlist.Url, overrideOptions: options);

            if (result.Success && result.Data != null)
            {
                // Check if this is a playlist result with entries
                var entries = result.Data.Entries;
                if (entries == null || entries.Count() == 0)
                {
                    // Single video result, skip
                    _logger.LogInformation("Playlist {PlaylistName} returned single video, not a playlist", playlist.Name);
                }
                else
                {
                    // Process each video entry from the playlist
                    foreach (var entry in entries.Take(MaxVideosToCheck))
                    {
                        if (string.IsNullOrEmpty(entry.ID))
                            continue;

                        // Check if video is already DOWNLOADED (status = Complete)
                        var videoUrl = $"https://www.youtube.com/watch?v={entry.ID}";
                        var isDownloaded = await _videoRepository.IsDownloadedByVideoIdAsync(entry.ID);
                        var existingVideo = await _videoRepository.GetByUrlAsync(videoUrl);

                        Video video;
                        bool isNewVideo = !isDownloaded; // New = not yet downloaded

                        if (existingVideo == null)
                        {
                            // Video not in database - add it
                            video = new Video
                            {
                                Url = videoUrl,
                                Title = entry.Title ?? "Untitled",
                                Description = entry.Description,
                                ThumbnailUrl = entry.Thumbnail,
                                Duration = entry.Duration.HasValue ? TimeSpan.FromSeconds(entry.Duration.Value) : null,
                                UploadDate = entry.UploadDate,
                                Uploader = entry.Uploader,
                                ViewCount = entry.ViewCount,
                                LikeCount = entry.LikeCount,
                                ChannelId = playlist.ChannelId,
                                Status = Models.Data.DownloadStatus.Queued,
                                CreatedAt = DateTime.UtcNow
                            };

                            video = await _videoRepository.AddAsync(video);
                        }
                        else
                        {
                            video = existingVideo;
                        }

                        // Check if video is already linked to this playlist
                        var existingLink = playlist.PlaylistVideos?
                            .FirstOrDefault(pv => pv.VideoId == video.Id);

                        if (existingLink == null)
                        {
                            // Link video to playlist via PlaylistVideo join table
                            var playlistVideo = new PlaylistVideo
                            {
                                Playlist = playlist,
                                PlaylistId = playlist.Id,
                                Video = video,
                                VideoId = video.Id,
                                Position = 0 // Position is not available in VideoData, would need playlist-specific fetch
                            };

                            // Note: The PlaylistVideo entity will be added through EF Core navigation properties
                            // when we reload the playlist or explicitly add it to the context
                            if (playlist.PlaylistVideos == null)
                            {
                                playlist.PlaylistVideos = new List<PlaylistVideo>();
                            }
                            playlist.PlaylistVideos.Add(playlistVideo);

                            if (isNewVideo)
                            {
                                newVideos.Add(video);
                            }
                        }
                    }

                    // Update playlist with new video links
                    await _playlistRepository.UpdateAsync(playlist);
                }
            }

            // Update last checked time
            playlist.LastChecked = DateTime.UtcNow;
            await _playlistRepository.UpdateAsync(playlist);

            _logger.LogInformation("Checked playlist {PlaylistName} - found {Count} new videos", playlist.Name, newVideos.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check playlist {PlaylistName} (ID: {PlaylistId}) for new videos", playlist.Name, playlistId);
        }

        return newVideos;
    }

    public async Task<ChannelCheckResult> CheckPlaylistForNewVideosWithDetailsAsync(int playlistId)
    {
        var result = new ChannelCheckResult();
        var stopwatch = Stopwatch.StartNew();

        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Starting playlist check for ID: {playlistId}");

        var playlist = await _playlistRepository.GetByIdAsync(playlistId);
        if (playlist == null)
        {
            result.Success = false;
            result.ErrorMessage = $"Playlist not found: ID {playlistId}";
            result.ToolOutput.Add($"[ERROR] Playlist not found: ID {playlistId}");
            return result;
        }

        result.ChannelName = playlist.Name; // Using ChannelName field for playlist name
        result.Url = playlist.Url;
        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Playlist: {playlist.Name}");
        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] URL: {playlist.Url}");
        result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Running yt-dlp data fetch (up to {MaxVideosToCheck} videos)...");

        try
        {
            // Use options to fetch more than the first page
            var options = CreateFetchOptions();
            var fetchResult = await _ytdl.RunVideoDataFetchAsync(playlist.Url, overrideOptions: options);

            // Log yt-dlp output
            if (fetchResult.ErrorOutput != null && fetchResult.ErrorOutput.Length > 0)
            {
                result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] yt-dlp stderr:");
                foreach (var line in fetchResult.ErrorOutput)
                {
                    result.ToolOutput.Add($"  {line}");
                }
            }

            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] yt-dlp result: Success={fetchResult.Success}");

            if (!fetchResult.Success)
            {
                result.Success = false;
                result.ErrorMessage = string.Join(Environment.NewLine, fetchResult.ErrorOutput ?? Array.Empty<string>());
                result.ToolOutput.Add($"[ERROR] yt-dlp fetch failed");
                return result;
            }

            if (fetchResult.Data == null)
            {
                result.Success = false;
                result.ErrorMessage = "yt-dlp returned no data";
                result.ToolOutput.Add($"[ERROR] yt-dlp returned null data");
                return result;
            }

            // Log data info
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Data type: {fetchResult.Data.ResultType}");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Data ID: {fetchResult.Data.ID}");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Data title: {fetchResult.Data.Title}");

            var entries = fetchResult.Data.Entries;
            if (entries == null || !entries.Any())
            {
                result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] No entries found in result");
                result.Success = true;
                return result;
            }

            var entryList = entries.ToList();
            result.TotalEntriesFound = entryList.Count;
            var totalToProcess = Math.Min(entryList.Count, MaxVideosToCheck);
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Total entries found: {entryList.Count}");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Processing {totalToProcess} videos...");

            int processed = 0;
            foreach (var entry in entryList.Take(MaxVideosToCheck))
            {
                processed++;
                if (string.IsNullOrEmpty(entry.ID))
                {
                    result.ToolOutput.Add($"  [{processed}/{totalToProcess}] Skipped: no ID");
                    continue;
                }

                var videoUrl = $"https://www.youtube.com/watch?v={entry.ID}";
                var isDownloaded = await _videoRepository.IsDownloadedByVideoIdAsync(entry.ID);
                var existingVideo = await _videoRepository.GetByUrlAsync(videoUrl);

                Video video;
                bool isNewVideo = !isDownloaded; // New = not yet downloaded

                if (existingVideo == null)
                {
                    // Download thumbnail first
                    var thumbnailPath = await DownloadThumbnailAsync(entry.Thumbnail, entry.ID, entry.Uploader ?? playlist.Name);

                    video = new Video
                    {
                        Url = videoUrl,
                        Title = entry.Title ?? "Untitled",
                        Description = entry.Description,
                        ThumbnailUrl = entry.Thumbnail,
                        ThumbnailFilePath = thumbnailPath,
                        Duration = entry.Duration.HasValue ? TimeSpan.FromSeconds(entry.Duration.Value) : null,
                        UploadDate = entry.UploadDate,
                        Uploader = entry.Uploader,
                        ViewCount = entry.ViewCount,
                        LikeCount = entry.LikeCount,
                        ChannelId = playlist.ChannelId,
                        Status = Models.Data.DownloadStatus.Queued,
                        CreatedAt = DateTime.UtcNow
                    };

                    video = await _videoRepository.AddAsync(video);
                    var thumbStatus = thumbnailPath != null ? "📷" : "";
                    result.ToolOutput.Add($"  [{processed}/{totalToProcess}] NEW{thumbStatus} (not in DB): {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                }
                else if (isDownloaded)
                {
                    video = existingVideo;
                    result.ExistingVideosSkipped++;
                    result.ToolOutput.Add($"  [{processed}/{totalToProcess}] Downloaded: {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                }
                else
                {
                    video = existingVideo;
                    result.ToolOutput.Add($"  [{processed}/{totalToProcess}] NEW (queued/failed): {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                }

                // Link video to playlist if not already linked
                var existingLink = playlist.PlaylistVideos?.FirstOrDefault(pv => pv.VideoId == video.Id);
                if (existingLink == null)
                {
                    var playlistVideo = new PlaylistVideo
                    {
                        Playlist = playlist,
                        PlaylistId = playlist.Id,
                        Video = video,
                        VideoId = video.Id,
                        Position = 0
                    };

                    if (playlist.PlaylistVideos == null)
                    {
                        playlist.PlaylistVideos = new List<PlaylistVideo>();
                    }
                    playlist.PlaylistVideos.Add(playlistVideo);

                    if (isNewVideo)
                    {
                        result.NewVideos.Add(video);
                    }
                }
            }

            await _playlistRepository.UpdateAsync(playlist);

            playlist.LastChecked = DateTime.UtcNow;
            await _playlistRepository.UpdateAsync(playlist);

            stopwatch.Stop();
            result.Success = true;
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Completed in {stopwatch.Elapsed.TotalSeconds:F1}s");
            result.ToolOutput.Add($"[{DateTime.Now:HH:mm:ss}] Summary: {result.NewVideos.Count} new, {result.ExistingVideosSkipped} existing, {result.TotalEntriesFound} total");

            _logger.LogInformation("Checked playlist {PlaylistName} with details - found {Count} new videos",
                playlist.Name, result.NewVideos.Count);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.ToolOutput.Add($"[ERROR] Exception: {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException != null)
            {
                result.ToolOutput.Add($"[ERROR] Inner: {ex.InnerException.Message}");
            }
            _logger.LogError(ex, "Failed to check playlist {PlaylistName} for new videos with details", playlist?.Name);
        }

        return result;
    }

    public async Task<ChannelCheckResult> CheckPlaylistForNewVideosStreamingAsync(int playlistId, Action<string> output)
    {
        var result = new ChannelCheckResult();
        var stopwatch = Stopwatch.StartNew();

        void Log(string msg) { output(msg); result.ToolOutput.Add(msg); }

        Log($"[{DateTime.Now:HH:mm:ss}] Starting playlist check for ID: {playlistId}");

        var playlist = await _playlistRepository.GetByIdAsync(playlistId);
        if (playlist == null)
        {
            result.Success = false;
            result.ErrorMessage = $"Playlist not found: ID {playlistId}";
            Log($"[ERROR] Playlist not found: ID {playlistId}");
            return result;
        }

        result.ChannelName = playlist.Name;
        result.Url = playlist.Url;
        Log($"[{DateTime.Now:HH:mm:ss}] Playlist: {playlist.Name}");
        Log($"[{DateTime.Now:HH:mm:ss}] URL: {playlist.Url}");
        Log($"[{DateTime.Now:HH:mm:ss}] Running yt-dlp data fetch (up to {MaxVideosToCheck} videos)...");

        try
        {
            var options = CreateFetchOptions();
            var fetchResult = await _ytdl.RunVideoDataFetchAsync(playlist.Url, overrideOptions: options);

            if (fetchResult.ErrorOutput != null && fetchResult.ErrorOutput.Length > 0)
            {
                Log($"[{DateTime.Now:HH:mm:ss}] yt-dlp stderr:");
                foreach (var line in fetchResult.ErrorOutput)
                {
                    Log($"  {line}");
                }
            }

            Log($"[{DateTime.Now:HH:mm:ss}] yt-dlp result: Success={fetchResult.Success}");

            if (!fetchResult.Success)
            {
                result.Success = false;
                result.ErrorMessage = string.Join(Environment.NewLine, fetchResult.ErrorOutput ?? Array.Empty<string>());
                Log($"[ERROR] yt-dlp fetch failed");
                return result;
            }

            if (fetchResult.Data == null)
            {
                result.Success = false;
                result.ErrorMessage = "yt-dlp returned no data";
                Log($"[ERROR] yt-dlp returned null data");
                return result;
            }

            Log($"[{DateTime.Now:HH:mm:ss}] Data type: {fetchResult.Data.ResultType}");
            Log($"[{DateTime.Now:HH:mm:ss}] Data ID: {fetchResult.Data.ID}");
            Log($"[{DateTime.Now:HH:mm:ss}] Data title: {fetchResult.Data.Title}");

            var entries = fetchResult.Data.Entries;
            if (entries == null || !entries.Any())
            {
                Log($"[{DateTime.Now:HH:mm:ss}] No entries found in result");
                result.Success = true;
                return result;
            }

            var entryList = entries.ToList();
            result.TotalEntriesFound = entryList.Count;
            var totalToProcess = Math.Min(entryList.Count, MaxVideosToCheck);
            Log($"[{DateTime.Now:HH:mm:ss}] Total entries found: {entryList.Count}");
            Log($"[{DateTime.Now:HH:mm:ss}] Processing {totalToProcess} videos...");

            int processed = 0;
            foreach (var entry in entryList.Take(MaxVideosToCheck))
            {
                processed++;
                if (string.IsNullOrEmpty(entry.ID))
                {
                    Log($"  [{processed}/{totalToProcess}] Skipped: no ID");
                    continue;
                }

                var videoUrl = $"https://www.youtube.com/watch?v={entry.ID}";
                var isDownloaded = await _videoRepository.IsDownloadedByVideoIdAsync(entry.ID);
                var existingVideo = await _videoRepository.GetByUrlAsync(videoUrl);

                Video video;
                bool isNewVideo = !isDownloaded;

                if (existingVideo == null)
                {
                    // Download thumbnail first
                    var thumbnailPath = await DownloadThumbnailAsync(entry.Thumbnail, entry.ID, entry.Uploader ?? playlist.Name);

                    video = new Video
                    {
                        Url = videoUrl,
                        Title = entry.Title ?? "Untitled",
                        Description = entry.Description,
                        ThumbnailUrl = entry.Thumbnail,
                        ThumbnailFilePath = thumbnailPath,
                        Duration = entry.Duration.HasValue ? TimeSpan.FromSeconds(entry.Duration.Value) : null,
                        UploadDate = entry.UploadDate,
                        Uploader = entry.Uploader,
                        ViewCount = entry.ViewCount,
                        LikeCount = entry.LikeCount,
                        ChannelId = playlist.ChannelId,
                        Status = Models.Data.DownloadStatus.Queued,
                        CreatedAt = DateTime.UtcNow
                    };

                    video = await _videoRepository.AddAsync(video);
                    var thumbStatus = thumbnailPath != null ? "📷" : "";
                    Log($"  [{processed}/{totalToProcess}] NEW{thumbStatus} (not in DB): {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                }
                else if (isDownloaded)
                {
                    video = existingVideo;
                    result.ExistingVideosSkipped++;
                    Log($"  [{processed}/{totalToProcess}] Downloaded: {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                }
                else
                {
                    video = existingVideo;
                    Log($"  [{processed}/{totalToProcess}] NEW (queued/failed): {entry.ID} - {(entry.Title?.Length > 40 ? entry.Title[..40] : entry.Title ?? "Untitled")}...");
                }

                var existingLink = playlist.PlaylistVideos?.FirstOrDefault(pv => pv.VideoId == video.Id);
                if (existingLink == null)
                {
                    var playlistVideo = new PlaylistVideo
                    {
                        Playlist = playlist,
                        PlaylistId = playlist.Id,
                        Video = video,
                        VideoId = video.Id,
                        Position = 0
                    };

                    if (playlist.PlaylistVideos == null)
                    {
                        playlist.PlaylistVideos = new List<PlaylistVideo>();
                    }
                    playlist.PlaylistVideos.Add(playlistVideo);

                    if (isNewVideo)
                    {
                        result.NewVideos.Add(video);
                    }
                }
            }

            await _playlistRepository.UpdateAsync(playlist);
            playlist.LastChecked = DateTime.UtcNow;
            await _playlistRepository.UpdateAsync(playlist);

            stopwatch.Stop();
            result.Success = true;
            Log($"[{DateTime.Now:HH:mm:ss}] Completed in {stopwatch.Elapsed.TotalSeconds:F1}s");
            Log($"[{DateTime.Now:HH:mm:ss}] Summary: {result.NewVideos.Count} new, {result.ExistingVideosSkipped} downloaded, {result.TotalEntriesFound} total");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Success = false;
            result.ErrorMessage = ex.Message;
            Log($"[ERROR] Exception: {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Log($"[ERROR] Inner: {ex.InnerException.Message}");
            }
            _logger.LogError(ex, "Failed to check playlist {PlaylistName} for new videos streaming", playlist?.Name);
        }

        return result;
    }

    public async Task<IEnumerable<Video>> CheckAllSubscriptionsForNewVideosAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("Checking all subscriptions for new videos...");

        var allNewVideos = new List<Video>();

        try
        {
            // Check all subscribed channels
            var channels = await _channelRepository.GetSubscribedAsync();
            var channelCount = channels.Count();
            _logger.LogDebug("Found {Count} subscribed channels to check", channelCount);

            foreach (var channel in channels)
            {
                var newVideos = await CheckChannelForNewVideosAsync(channel.Id);
                allNewVideos.AddRange(newVideos);
            }

            // Check all subscribed playlists
            var playlists = await _playlistRepository.GetSubscribedAsync();
            var playlistCount = playlists.Count();
            _logger.LogDebug("Found {Count} subscribed playlists to check", playlistCount);

            foreach (var playlist in playlists)
            {
                var newVideos = await CheckPlaylistForNewVideosAsync(playlist.Id);
                allNewVideos.AddRange(newVideos);
            }

            stopwatch.Stop();

            _logger.LogPerformance("CheckAllSubscriptions", stopwatch.Elapsed, new
            {
                ChannelsChecked = channelCount,
                PlaylistsChecked = playlistCount,
                TotalNewVideos = allNewVideos.Count
            });

            _logger.LogInformation("Checked all subscriptions - {ChannelCount} channels, {PlaylistCount} playlists, {NewVideoCount} new videos found in {Duration}s",
                channelCount, playlistCount, allNewVideos.Count, stopwatch.Elapsed.TotalSeconds);

            return allNewVideos;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to check all subscriptions after {Duration}ms", stopwatch.ElapsedMilliseconds);
            throw;
        }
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

    #region Thumbnail Download

    /// <summary>
    /// Returns the library entry for a channel video, adding it only when its URL is not in the library yet.
    /// Channel checks run repeatedly, so adding unconditionally would create a duplicate on every check.
    /// </summary>
    private async Task<(Video Video, bool IsNew)> GetOrAddChannelVideoAsync(
        VideoData entry,
        Channel channel,
        bool downloadThumbnail)
    {
        var videoUrl = $"https://www.youtube.com/watch?v={entry.ID}";
        var existing = await _videoRepository.GetByUrlAsync(videoUrl);

        if (existing != null)
        {
            _logger.LogDebug("Video already in library: VideoId={VideoId}, Url={Url}", existing.Id, videoUrl);

            if (downloadThumbnail && string.IsNullOrEmpty(existing.ThumbnailFilePath))
            {
                var existingThumbnail = await DownloadThumbnailAsync(entry.Thumbnail, entry.ID, channel.Name);
                if (existingThumbnail != null)
                {
                    existing.ThumbnailFilePath = existingThumbnail;
                    await _videoRepository.UpdateAsync(existing);
                }
            }

            return (existing, false);
        }

        var thumbnailPath = downloadThumbnail
            ? await DownloadThumbnailAsync(entry.Thumbnail, entry.ID, channel.Name)
            : null;

        var added = await _videoRepository.AddAsync(new Video
        {
            Url = videoUrl,
            Title = entry.Title ?? "Untitled",
            Description = entry.Description,
            ThumbnailUrl = entry.Thumbnail,
            ThumbnailFilePath = thumbnailPath,
            Duration = entry.Duration.HasValue ? TimeSpan.FromSeconds(entry.Duration.Value) : null,
            UploadDate = entry.UploadDate,
            Uploader = entry.Uploader ?? channel.Name,
            ViewCount = entry.ViewCount,
            LikeCount = entry.LikeCount,
            ChannelId = channel.Id,
            Status = Models.Data.DownloadStatus.Queued,
            CreatedAt = DateTime.UtcNow
        });

        return (added, true);
    }

    /// <summary>
    /// Downloads a thumbnail from URL and saves it locally.
    /// Returns the local file path or null if download failed.
    /// </summary>
    private async Task<string?> DownloadThumbnailAsync(string? thumbnailUrl, string videoId, string? channelName)
    {
        if (string.IsNullOrEmpty(thumbnailUrl))
            return null;

        try
        {
            // Create .thumbs folder in download directory
            var thumbsFolder = Path.Combine(_downloadFolder, ".thumbs");
            if (!string.IsNullOrEmpty(channelName))
            {
                // Organize thumbnails by channel
                var sanitizedChannel = SanitizeFolderName(channelName);
                thumbsFolder = Path.Combine(thumbsFolder, sanitizedChannel);
            }
            Directory.CreateDirectory(thumbsFolder);

            // Determine file extension from URL or default to .webp
            var extension = ".webp";
            if (thumbnailUrl.Contains(".jpg", StringComparison.OrdinalIgnoreCase) ||
                thumbnailUrl.Contains(".jpeg", StringComparison.OrdinalIgnoreCase))
                extension = ".jpg";
            else if (thumbnailUrl.Contains(".png", StringComparison.OrdinalIgnoreCase))
                extension = ".png";

            var fileName = $"{videoId}{extension}";
            var filePath = Path.Combine(thumbsFolder, fileName);

            // Skip if already exists
            if (File.Exists(filePath))
            {
                _logger.LogDebug("Thumbnail already exists: {Path}", filePath);
                return filePath;
            }

            // Download thumbnail
            var response = await _httpClient.GetAsync(thumbnailUrl);
            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(filePath, bytes);
                _logger.LogDebug("Downloaded thumbnail: {Path} ({Size} bytes)", filePath, bytes.Length);
                return filePath;
            }
            else
            {
                _logger.LogWarning("Failed to download thumbnail: {Url}, Status={Status}",
                    thumbnailUrl, response.StatusCode);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Error downloading thumbnail: {Url}, Error={Error}", thumbnailUrl, ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Sanitizes a string to be used as a valid folder name.
    /// </summary>
    private static string SanitizeFolderName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Unknown";

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new System.Text.StringBuilder(name.Length);
        foreach (var c in name)
        {
            if (Array.IndexOf(invalidChars, c) >= 0)
                sanitized.Append('_');
            else
                sanitized.Append(c);
        }

        var result = sanitized.ToString().Trim().TrimEnd('.');
        if (string.IsNullOrWhiteSpace(result))
            return "Unknown";

        if (result.Length > 200)
            result = result.Substring(0, 200);

        return result;
    }

    #endregion
}
