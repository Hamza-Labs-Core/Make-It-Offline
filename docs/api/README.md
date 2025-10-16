# API Documentation

## Service Interfaces

### Core Services

- [IDownloadService](IDownloadService.md) - Video download management
- [IDownloadQueueManager](IDownloadQueueManager.md) - Queue operations
- [ISearchService](ISearchService.md) - Full-text search functionality
- [ISubscriptionService](ISubscriptionService.md) - Channel/playlist subscriptions
- [IProfilesService](IProfilesService.md) - Download profiles management
- [ILoggerService](ILoggerService.md) - Application logging
- [IErrorTrackingService](IErrorTrackingService.md) - Error tracking and recovery

### Repository Interfaces

- [IVideoRepository](IVideoRepository.md) - Video data access
- [IChannelRepository](IChannelRepository.md) - Channel data access
- [IPlaylistRepository](IPlaylistRepository.md) - Playlist data access
- [IQueueRepository](IQueueRepository.md) - Queue persistence

## Models

### Core Models
- [DownloadItem](models/DownloadItem.md) - Download queue item
- [Video](models/Video.md) - Video entity
- [Channel](models/Channel.md) - Channel entity
- [Playlist](models/Playlist.md) - Playlist entity
- [DownloadProfile](models/DownloadProfile.md) - Quality profile

### DTOs
- [SearchResult](models/SearchResult.md) - Search result with scoring
- [QueueStatistics](models/QueueStatistics.md) - Queue metrics
- [SubscriptionStats](models/SubscriptionStats.md) - Subscription metrics

## Quick Reference

### Download Management

```csharp
public interface IDownloadService
{
    Task<DownloadItem> AddDownloadAsync(string url, DownloadOptions options);
    Task StartDownloadAsync(DownloadItem item);
    Task PauseDownloadAsync(int downloadId);
    Task CancelDownloadAsync(int downloadId);
    Task<VideoInfo> GetVideoInfoAsync(string url);
}
```

### Queue Management

```csharp
public interface IDownloadQueueManager
{
    Task<QueueItem> AddToQueueAsync(DownloadItem item);
    Task RemoveFromQueueAsync(int id);
    Task SetPriorityAsync(int id, DownloadPriority priority);
    Task<QueueStatistics> GetStatisticsAsync();
    event EventHandler<QueueChangedEventArgs> QueueChanged;
}
```

### Search Operations

```csharp
public interface ISearchService
{
    Task<IEnumerable<SearchResult>> SearchAsync(
        string query,
        SearchFilters? filters = null,
        SearchSortOptions? sortOptions = null);

    Task<IEnumerable<string>> GetSuggestionsAsync(string partialQuery);
    Task SaveSearchAsync(string query, SearchFilters? filters, string? name);
    Task RebuildSearchIndexAsync();
}
```

### Subscription Management

```csharp
public interface ISubscriptionService
{
    Task<Channel> SubscribeToChannelAsync(string url, bool autoDownload);
    Task<Playlist> SubscribeToPlaylistAsync(string url, bool autoDownload);
    Task<IEnumerable<Video>> CheckChannelForNewVideosAsync(int channelId);
    Task<IEnumerable<Video>> CheckAllSubscriptionsForNewVideosAsync();
}
```

---

*For detailed API documentation, see individual interface files.*