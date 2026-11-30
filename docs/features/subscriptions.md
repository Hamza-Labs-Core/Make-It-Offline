# Subscriptions System

## Overview

The Subscriptions system enables users to follow YouTube channels and playlists, automatically checking for new content and optionally downloading videos as they become available. This feature transforms Make-It-Offline into a powerful content aggregation tool.

## Architecture

```mermaid
graph TD
    A[User Interface] --> B[SubscriptionService]
    B --> C[Channel Repository]
    B --> D[Playlist Repository]
    B --> E[YoutubeDLSharp]

    F[BackgroundPollingService] --> B
    F --> G[Auto-Download Rules]

    B --> H[DownloadService]
    H --> I[Download Queue]

    J[Database] --> C
    J --> D

    K[Scheduler] --> F
```

## Core Components

### SubscriptionService
**Location**: `/src/MakeItOffline/Services/SubscriptionService.cs`

```csharp
public interface ISubscriptionService
{
    // Channel operations
    Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload = false);
    Task UnsubscribeFromChannelAsync(int channelId);
    Task<IEnumerable<Channel>> GetAllChannelSubscriptionsAsync();
    Task UpdateChannelSettingsAsync(int channelId, bool autoDownload);

    // Playlist operations
    Task<Playlist> SubscribeToPlaylistAsync(string url, bool autoDownload = false);
    Task UnsubscribeFromPlaylistAsync(int playlistId);
    Task<IEnumerable<Playlist>> GetAllPlaylistSubscriptionsAsync();

    // Content checking
    Task<IEnumerable<Video>> CheckChannelForNewVideosAsync(int channelId);
    Task<IEnumerable<Video>> CheckPlaylistForNewVideosAsync(int playlistId);
    Task<IEnumerable<Video>> CheckAllSubscriptionsForNewVideosAsync();
}
```

### BackgroundPollingService
**Location**: `/src/MakeItOffline/Services/BackgroundPollingService.cs`

```csharp
public class BackgroundPollingService : BackgroundService
{
    private readonly TimeSpan _pollingInterval;
    private readonly ISubscriptionService _subscriptionService;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await CheckSubscriptionsAsync();
            await Task.Delay(_pollingInterval, stoppingToken);
        }
    }
}
```

## Data Models

### Channel Model

```csharp
public class Channel
{
    public int Id { get; set; }
    public string Url { get; set; }
    public string Name { get; set; }
    public string? ChannelId { get; set; }  // YouTube channel ID
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public int? SubscriberCount { get; set; }

    // Subscription settings
    public bool IsSubscribed { get; set; }
    public bool AutoDownload { get; set; }
    public int? DefaultProfileId { get; set; }
    public DownloadProfile? DefaultProfile { get; set; }

    // Tracking
    public DateTime? LastChecked { get; set; }
    public DateTime CreatedAt { get; set; }

    // Relationships
    public ICollection<Video> Videos { get; set; }
}
```

### Playlist Model

```csharp
public class Playlist
{
    public int Id { get; set; }
    public string Url { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }

    // Subscription settings
    public bool IsSubscribed { get; set; }
    public bool AutoDownload { get; set; }
    public int? DefaultProfileId { get; set; }

    // Tracking
    public DateTime? LastChecked { get; set; }
    public int? VideoCount { get; set; }

    // Relationships
    public int? ChannelId { get; set; }
    public Channel? Channel { get; set; }
    public ICollection<PlaylistVideo> PlaylistVideos { get; set; }
}
```

## Subscription Management

### Adding Subscriptions

```csharp
// Subscribe to a channel
public async Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload = false)
{
    // Check if already exists
    var existing = await _channelRepository.GetByUrlAsync(url);
    if (existing != null)
    {
        existing.IsSubscribed = true;
        existing.AutoDownload = autoDownload;
        return await _channelRepository.UpdateAsync(existing);
    }

    // Create new subscription
    var channel = new Channel
    {
        Url = url,
        Name = "Loading...",  // Updated when metadata fetched
        IsSubscribed = true,
        AutoDownload = autoDownload,
        CreatedAt = DateTime.UtcNow
    };

    channel = await _channelRepository.AddAsync(channel);

    // Fetch metadata asynchronously
    _ = Task.Run(async () => await FetchChannelMetadataAsync(channel));

    return channel;
}
```

### Metadata Fetching

```csharp
public async Task<Channel> FetchChannelMetadataAsync(Channel channel)
{
    var result = await _ytdl.RunVideoDataFetch(channel.Url);

    if (result.Success && result.Data != null)
    {
        var data = result.Data;

        channel.Name = data.Channel ?? data.Title ?? channel.Name;
        channel.Description = data.Description;
        channel.ThumbnailUrl = data.Thumbnail;
        channel.ChannelId = data.ChannelID;
        channel.SubscriberCount = data.ChannelFollowerCount;

        await _channelRepository.UpdateAsync(channel);
    }

    return channel;
}
```

## Where Downloads Are Saved

Each channel and playlist can have its own download folder (`DownloadFolder`). New videos are saved in:

1. The channel's folder, when it has one.
2. Otherwise the folder of a playlist containing the video.
3. Otherwise `<download folder>\<channel name>`, or the download folder itself for videos without a channel.

A download profile whose output template already sorts by `%(channel)s` or `%(uploader)s` keeps its own layout. If the folder is on a drive that is not connected, the download fails with a message naming the folder instead of saving somewhere else.

**Companion files.** Next to each video the download saves `Title.info.json`, `Title.description`, `Title.jpg` and `Title.<lang>.vtt` for every creator-made subtitle (auto-generated and live-chat tracks are skipped), the same layout Tartube uses. Dubbed audio tracks are saved as `Title.<lang>.<ext>`: a track counts as a dub when the video has an audio track YouTube marks "original" and this track is in another language. Settings → Download Behavior turns each kind off; subtitle languages from subtitle settings or a download profile replace the default.

**Tartube imports.** Tartube keeps every channel and playlist in a folder named after it inside its downloads folder. The import stores that folder for each channel and playlist; importing again fills it in for ones that lack it. Libraries imported before folders were stored are repaired at startup: a channel gets the folder holding most of its downloaded videos (files the app saved into its own download folder are ignored), and playlists and channels without downloaded videos get the existing folder named after them. A folder that is already set is never changed.

## Checking for New Content

### Channel Checking Algorithm

```csharp
public async Task<IEnumerable<Video>> CheckChannelForNewVideosAsync(int channelId)
{
    var channel = await _channelRepository.GetByIdAsync(channelId);
    var newVideos = new List<Video>();

    // Fetch latest videos from channel
    var result = await _ytdl.RunVideoDataFetch(channel.Url);

    if (result.Success && result.Data?.Entries != null)
    {
        // Process each video entry (limit to recent 50)
        foreach (var entry in result.Data.Entries.Take(50))
        {
            // Check if video already exists
            var existingVideo = await _videoRepository.GetByUrlAsync(entry.Url);

            if (existingVideo == null)
            {
                // New video detected
                var newVideo = CreateVideoFromEntry(entry, channel);
                newVideo = await _videoRepository.AddAsync(newVideo);
                newVideos.Add(newVideo);

                // Auto-download if enabled
                if (channel.AutoDownload)
                {
                    await QueueForDownloadAsync(newVideo, channel.DefaultProfile);
                }
            }
        }
    }

    // Update last checked time
    channel.LastChecked = DateTime.UtcNow;
    await _channelRepository.UpdateAsync(channel);

    _logger.LogInformation(
        "Checked channel {Name}: {Count} new videos",
        channel.Name,
        newVideos.Count
    );

    return newVideos;
}
```

### Playlist Checking

```csharp
public async Task<IEnumerable<Video>> CheckPlaylistForNewVideosAsync(int playlistId)
{
    var playlist = await _playlistRepository.GetByIdAsync(playlistId);
    var newVideos = new List<Video>();

    var result = await _ytdl.RunVideoDataFetch(playlist.Url);

    if (result.Success && result.Data?.Entries != null)
    {
        foreach (var entry in result.Data.Entries.Take(100))  // Playlists can be larger
        {
            var video = await ProcessPlaylistEntry(entry, playlist);
            if (video != null)
            {
                newVideos.Add(video);
            }
        }
    }

    playlist.LastChecked = DateTime.UtcNow;
    playlist.VideoCount = playlist.PlaylistVideos?.Count ?? 0;
    await _playlistRepository.UpdateAsync(playlist);

    return newVideos;
}
```

## Auto-Download Rules

### Rule Configuration

```csharp
public class AutoDownloadRule
{
    public int Id { get; set; }
    public int SubscriptionId { get; set; }
    public RuleType Type { get; set; }  // Channel or Playlist

    // Conditions
    public string? TitleContains { get; set; }
    public string? TitleExcludes { get; set; }
    public TimeSpan? MinDuration { get; set; }
    public TimeSpan? MaxDuration { get; set; }
    public int? MaxAgeInDays { get; set; }
    public string? DescriptionContains { get; set; }

    // Actions
    public bool ShouldDownload { get; set; }
    public DownloadPriority Priority { get; set; }
    public int? ProfileId { get; set; }
    public bool NotifyOnly { get; set; }
}
```

### Rule Evaluation

```csharp
public bool EvaluateRule(AutoDownloadRule rule, Video video)
{
    // Title conditions
    if (!string.IsNullOrEmpty(rule.TitleContains))
    {
        if (!video.Title.Contains(rule.TitleContains, StringComparison.OrdinalIgnoreCase))
            return false;
    }

    if (!string.IsNullOrEmpty(rule.TitleExcludes))
    {
        if (video.Title.Contains(rule.TitleExcludes, StringComparison.OrdinalIgnoreCase))
            return false;
    }

    // Duration conditions
    if (rule.MinDuration.HasValue && video.Duration < rule.MinDuration)
        return false;

    if (rule.MaxDuration.HasValue && video.Duration > rule.MaxDuration)
        return false;

    // Age conditions
    if (rule.MaxAgeInDays.HasValue)
    {
        var age = DateTime.UtcNow - (video.UploadDate ?? video.CreatedAt);
        if (age.TotalDays > rule.MaxAgeInDays)
            return false;
    }

    return true;  // All conditions met
}
```

## Background Polling

### Polling Configuration

```csharp
public class PollingConfiguration
{
    public TimeSpan DefaultInterval { get; set; } = TimeSpan.FromHours(6);
    public TimeSpan MinimumInterval { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan MaximumInterval { get; set; } = TimeSpan.FromDays(7);

    public Dictionary<int, TimeSpan> ChannelIntervals { get; set; } = new();
    public Dictionary<int, TimeSpan> PlaylistIntervals { get; set; } = new();

    public bool EnableDuringActiveHours { get; set; } = true;
    public TimeSpan ActiveHoursStart { get; set; } = TimeSpan.FromHours(6);
    public TimeSpan ActiveHoursEnd { get; set; } = TimeSpan.FromHours(23);
}
```

### Smart Polling

```csharp
public class SmartPollingScheduler
{
    public TimeSpan CalculateNextCheckInterval(Channel channel)
    {
        // More frequent checks for active channels
        var daysSinceLastVideo = (DateTime.UtcNow - channel.LastVideoDate).TotalDays;

        return daysSinceLastVideo switch
        {
            < 1 => TimeSpan.FromHours(2),    // Very active
            < 7 => TimeSpan.FromHours(6),    // Active
            < 30 => TimeSpan.FromDays(1),    // Moderate
            < 90 => TimeSpan.FromDays(3),    // Inactive
            _ => TimeSpan.FromDays(7)        // Very inactive
        };
    }
}
```

## Subscription Groups

### Group Management

```csharp
public class SubscriptionGroup
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public string? IconColor { get; set; }

    // Settings
    public bool AutoDownload { get; set; }
    public int? DefaultProfileId { get; set; }
    public TimeSpan? CheckInterval { get; set; }

    // Members
    public ICollection<Channel> Channels { get; set; }
    public ICollection<Playlist> Playlists { get; set; }
}
```

### Group Operations

```csharp
public async Task ApplyGroupSettingsAsync(SubscriptionGroup group)
{
    // Apply settings to all channels in group
    foreach (var channel in group.Channels)
    {
        channel.AutoDownload = group.AutoDownload;
        channel.DefaultProfileId = group.DefaultProfileId;
        await _channelRepository.UpdateAsync(channel);
    }

    // Apply to playlists
    foreach (var playlist in group.Playlists)
    {
        playlist.AutoDownload = group.AutoDownload;
        playlist.DefaultProfileId = group.DefaultProfileId;
        await _playlistRepository.UpdateAsync(playlist);
    }
}
```

## Statistics & Analytics

### Subscription Statistics

```csharp
public class SubscriptionStats
{
    public int TotalChannels { get; set; }
    public int SubscribedChannels { get; set; }
    public int ActiveChannels { get; set; }  // Posted in last 30 days

    public int TotalPlaylists { get; set; }
    public int SubscribedPlaylists { get; set; }

    public int NewVideosToday { get; set; }
    public int NewVideosThisWeek { get; set; }
    public int NewVideosThisMonth { get; set; }

    public int AutoDownloadedToday { get; set; }
    public long TotalDownloadedBytes { get; set; }

    public Dictionary<string, int> TopChannelsByVideos { get; set; }
    public Dictionary<DayOfWeek, int> VideosByDayOfWeek { get; set; }
}
```

### Analytics Dashboard

```csharp
public async Task<SubscriptionAnalytics> GetAnalyticsAsync(DateRange range)
{
    return new SubscriptionAnalytics
    {
        MostActiveChannel = await GetMostActiveChannelAsync(range),
        AverageVideosPerChannel = await CalculateAverageVideosAsync(range),
        PeakUploadTime = await FindPeakUploadTimeAsync(range),
        GrowthRate = await CalculateGrowthRateAsync(range),
        StorageUsed = await CalculateStorageUsedAsync(range)
    };
}
```

## Notifications

### New Content Notifications

```csharp
public class SubscriptionNotificationService
{
    public async Task NotifyNewVideosAsync(Channel channel, IEnumerable<Video> newVideos)
    {
        var notification = new Notification
        {
            Title = $"New videos from {channel.Name}",
            Message = $"{newVideos.Count()} new video(s) available",
            Type = NotificationType.NewContent,
            Actions = new[]
            {
                new NotificationAction("Download All", () => DownloadAllAsync(newVideos)),
                new NotificationAction("View", () => OpenChannelAsync(channel))
            }
        };

        await _notificationService.ShowAsync(notification);
    }
}
```

## Performance Optimization

### Batch Processing

```csharp
public async Task CheckSubscriptionsBatchAsync()
{
    const int batchSize = 10;
    var subscriptions = await GetAllSubscriptionsAsync();

    var batches = subscriptions.Chunk(batchSize);

    foreach (var batch in batches)
    {
        var tasks = batch.Select(s => CheckSubscriptionAsync(s));
        await Task.WhenAll(tasks);
        await Task.Delay(TimeSpan.FromSeconds(5));  // Rate limiting
    }
}
```

### Caching Strategy

```csharp
public class SubscriptionCache
{
    private readonly IMemoryCache _cache;

    public async Task<Channel?> GetChannelAsync(string url)
    {
        var cacheKey = $"channel_{url}";

        if (_cache.TryGetValue<Channel>(cacheKey, out var cached))
        {
            // Check if cache is still fresh
            if (cached.LastChecked > DateTime.UtcNow.AddHours(-1))
                return cached;
        }

        var channel = await FetchChannelAsync(url);
        _cache.Set(cacheKey, channel, TimeSpan.FromHours(1));
        return channel;
    }
}
```

## Testing

### Unit Tests

```csharp
[Fact]
public async Task SubscribeToChannel_NewChannel_CreatesSubscription()
{
    // Arrange
    var service = CreateSubscriptionService();
    var url = "https://youtube.com/c/testchannel";

    // Act
    var channel = await service.SubscribeToChannelAsync(url, autoDownload: true);

    // Assert
    Assert.NotNull(channel);
    Assert.True(channel.IsSubscribed);
    Assert.True(channel.AutoDownload);
    Assert.Equal(url, channel.Url);
}

[Fact]
public async Task CheckChannel_WithNewVideos_ReturnsNewVideos()
{
    // Arrange
    var channel = await CreateTestChannel();
    MockYtDlpResponse(channelUrl, testVideos);

    // Act
    var newVideos = await service.CheckChannelForNewVideosAsync(channel.Id);

    // Assert
    Assert.Equal(5, newVideos.Count());
}
```

## Future Enhancements

### Planned Features

1. **RSS Feed Integration**: Support RSS feeds alongside YouTube
2. **Multi-Platform Support**: Vimeo, Twitch, Dailymotion subscriptions
3. **Smart Recommendations**: AI-based channel suggestions
4. **Subscription Sharing**: Export/import subscription lists
5. **Webhook Support**: Real-time notifications via webhooks

### Advanced Features

```csharp
// Future: AI-powered content filtering
public class ContentFilter
{
    public async Task<bool> ShouldDownloadAsync(Video video)
    {
        var contentAnalysis = await _aiService.AnalyzeVideoAsync(video);

        return contentAnalysis.RelevanceScore > 0.7
            && !contentAnalysis.ContainsUnwantedContent
            && contentAnalysis.MatchesUserPreferences;
    }
}

// Future: Cross-platform subscription sync
public class SubscriptionSyncService
{
    public async Task SyncWithCloudAsync()
    {
        var localSubs = await GetLocalSubscriptionsAsync();
        var cloudSubs = await _cloudService.GetSubscriptionsAsync();

        var toUpload = localSubs.Except(cloudSubs);
        var toDownload = cloudSubs.Except(localSubs);

        await _cloudService.UploadSubscriptionsAsync(toUpload);
        await ImportSubscriptionsAsync(toDownload);
    }
}
```

---

*Last updated: October 2024 | Version 0.2.0-beta*