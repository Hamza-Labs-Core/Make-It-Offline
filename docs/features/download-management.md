# Download Management System

## Overview

The Make-It-Offline download management system provides a robust, queue-based architecture for downloading videos with support for concurrent operations, priority management, pause/resume functionality, and persistent state management.

## Architecture

```mermaid
graph TD
    A[User Interface] --> B[DownloadService]
    B --> C[DownloadQueueManager]
    C --> D[YoutubeDLSharp]
    C --> E[Database/Repository]
    D --> F[yt-dlp Process]
    F --> G[Video Sites]

    H[BackgroundPollingService] --> B
    I[SubscriptionService] --> B

    C --> J[Queue Persistence]
    J --> K[SQLite Database]
```

## Core Components

### DownloadService
**Location**: `/src/MakeItOffline/Services/DownloadService.cs`

The central service managing all download operations:

```csharp
public class DownloadService
{
    // Core methods
    Task<DownloadItem> AddDownloadAsync(string url, DownloadOptions options);
    Task StartDownloadAsync(DownloadItem item);
    Task PauseDownloadAsync(int downloadId);
    Task ResumeDownloadAsync(int downloadId);
    Task CancelDownloadAsync(int downloadId);
    Task RetryDownloadAsync(int downloadId);
}
```

**Key Features:**
- URL validation and metadata fetching
- Progress tracking with real-time updates
- Error handling with automatic retry
- Integration with download profiles
- Post-processing hooks

### DownloadQueueManager
**Location**: `/src/MakeItOffline/Services/DownloadQueueManager.cs`

Manages the download queue with advanced features:

```csharp
public class DownloadQueueManager : IDownloadQueueManager
{
    // Queue operations
    void AddToQueue(DownloadItem item);
    void RemoveFromQueue(int id);
    void SetPriority(int id, DownloadPriority priority);
    void MoveInQueue(int id, QueuePosition position);

    // Persistence
    Task SaveQueueStateAsync();
    Task LoadQueueStateAsync();
}
```

**Queue Features:**
- **Priority Levels**: High, Normal, Low
- **Concurrent Limits**: Configurable 1-10 simultaneous downloads
- **Smart Scheduling**: Higher priority items download first
- **Persistence**: Queue survives app restarts
- **Batch Operations**: Act on multiple items at once

## Download Flow

### 1. Adding a Download

```mermaid
sequenceDiagram
    participant User
    participant UI
    participant DownloadService
    participant QueueManager
    participant Database

    User->>UI: Add URL
    UI->>DownloadService: AddDownloadAsync(url, options)
    DownloadService->>DownloadService: Validate URL
    DownloadService->>DownloadService: Fetch Metadata
    DownloadService->>QueueManager: AddToQueue(item)
    QueueManager->>Database: Save Queue State
    QueueManager-->>UI: Download Added
    UI-->>User: Show in Queue
```

### 2. Processing Downloads

```csharp
// Concurrent download processing with SemaphoreSlim
private async Task ProcessQueueAsync()
{
    var semaphore = new SemaphoreSlim(_maxConcurrentDownloads);
    var tasks = new List<Task>();

    foreach (var item in _queue.OrderByDescending(i => i.Priority))
    {
        await semaphore.WaitAsync();
        tasks.Add(Task.Run(async () =>
        {
            try
            {
                await DownloadItemAsync(item);
            }
            finally
            {
                semaphore.Release();
            }
        }));
    }

    await Task.WhenAll(tasks);
}
```

### 3. Progress Tracking

Real-time progress updates using IProgress<T> pattern:

```csharp
public class DownloadProgress
{
    public int DownloadId { get; set; }
    public double Percentage { get; set; }
    public long BytesDownloaded { get; set; }
    public long TotalBytes { get; set; }
    public double SpeedBytesPerSecond { get; set; }
    public TimeSpan? ETA { get; set; }
    public DownloadStatus Status { get; set; }
}

// Usage in DownloadService
var progress = new Progress<DownloadProgress>(p =>
{
    _downloadProgress[p.DownloadId] = p;
    ProgressUpdated?.Invoke(this, p);
});
```

## Download Options

### Basic Options
```csharp
public class DownloadOptions
{
    public string OutputPath { get; set; }
    public string FileNameTemplate { get; set; }
    public DownloadProfile Profile { get; set; }
    public DownloadPriority Priority { get; set; }
    public bool DownloadSubtitles { get; set; }
    public bool DownloadThumbnail { get; set; }
    public bool EmbedMetadata { get; set; }
}
```

### Advanced Options via Profiles

Download profiles provide preset configurations:

```csharp
var profile = new DownloadProfile
{
    Name = "1080p Best",
    VideoQuality = "1080",
    AudioQuality = "192",
    Format = "mp4",
    EmbedSubtitles = true,
    EmbedThumbnail = true
};

// Apply profile to download
downloadOptions.Profile = profile;
```

## Queue Persistence

The queue is automatically persisted to database:

### Database Schema
```sql
CREATE TABLE DownloadQueueItems (
    Id INTEGER PRIMARY KEY,
    VideoId INTEGER REFERENCES Videos(Id),
    Url TEXT NOT NULL,
    Priority INTEGER DEFAULT 1,
    Status INTEGER DEFAULT 0,
    Progress REAL DEFAULT 0,
    Error TEXT,
    RetryCount INTEGER DEFAULT 0,
    AddedAt TEXT NOT NULL,
    StartedAt TEXT,
    CompletedAt TEXT,
    Options TEXT -- JSON serialized options
);
```

### Automatic Save Points
- When item is added/removed
- When priority changes
- When download starts/completes
- Every 30 seconds for progress
- On application shutdown

## Error Handling

### Retry Logic
```csharp
public class RetryPolicy
{
    public int MaxRetries { get; set; } = 3;
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromSeconds(5);
    public double BackoffMultiplier { get; set; } = 2.0;
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromMinutes(5);
}

// Exponential backoff implementation
for (int i = 0; i < retryPolicy.MaxRetries; i++)
{
    try
    {
        await DownloadAsync();
        break;
    }
    catch (Exception ex)
    {
        var delay = TimeSpan.FromMilliseconds(
            Math.Min(
                retryPolicy.InitialDelay.TotalMilliseconds * Math.Pow(retryPolicy.BackoffMultiplier, i),
                retryPolicy.MaxDelay.TotalMilliseconds
            )
        );
        await Task.Delay(delay);
    }
}
```

### Error Categories

| Error Type | Automatic Retry | User Action Required |
|------------|-----------------|---------------------|
| Network Timeout | Yes (3x) | Check connection |
| 404 Not Found | No | Video unavailable |
| 403 Forbidden | No | May need auth/VPN |
| Disk Full | No | Free space |
| Format Unavailable | Yes (lower quality) | Change profile |
| Rate Limited | Yes (with delay) | Wait or use proxy |

## Performance Optimizations

### 1. Concurrent Downloads
- Default: 3 simultaneous downloads
- Configurable: 1-10 based on bandwidth
- Smart scheduling prevents resource exhaustion

### 2. Memory Management
- Stream processing (no full file in memory)
- Chunked transfers (8KB default)
- Progress updates throttled to 500ms intervals

### 3. Database Optimizations
- Batch inserts for multiple URLs
- Indexed columns for quick lookups
- Async operations throughout

## Integration Points

### With Subscriptions
```csharp
// Auto-download from subscriptions
public async Task ProcessSubscriptionVideosAsync(Channel channel)
{
    var newVideos = await CheckForNewVideosAsync(channel);
    foreach (var video in newVideos)
    {
        if (channel.AutoDownload)
        {
            await _downloadService.AddDownloadAsync(
                video.Url,
                new DownloadOptions
                {
                    Profile = channel.DefaultProfile,
                    Priority = DownloadPriority.Low
                }
            );
        }
    }
}
```

### With Search System
```csharp
// Bulk download from search results
public async Task DownloadSearchResultsAsync(IEnumerable<SearchResult> results)
{
    var downloads = results.Select(r => new DownloadItem
    {
        Url = r.Video.Url,
        Title = r.Video.Title,
        Priority = DownloadPriority.Normal
    });

    await _queueManager.AddBatchAsync(downloads);
}
```

## Testing

The download management system has comprehensive test coverage:

### Unit Tests (35+ tests)
- URL validation
- Queue operations
- Priority management
- Progress tracking
- Error handling

### Integration Tests
- End-to-end download flow
- Queue persistence
- Concurrent operations
- Retry mechanisms

### Test Example
```csharp
[Fact]
public async Task AddDownload_ValidUrl_AddsToQueue()
{
    // Arrange
    var service = new DownloadService(_mockQueue, _mockLogger);
    var url = "https://youtube.com/watch?v=test";

    // Act
    var result = await service.AddDownloadAsync(url, new DownloadOptions());

    // Assert
    Assert.NotNull(result);
    Assert.Equal(DownloadStatus.Queued, result.Status);
    _mockQueue.Verify(q => q.AddToQueue(It.IsAny<DownloadItem>()), Times.Once);
}
```

## Configuration

### Application Settings
```json
{
  "Downloads": {
    "MaxConcurrentDownloads": 3,
    "DefaultOutputPath": "~/Videos/MakeItOffline",
    "FileNameTemplate": "%(title)s-%(id)s.%(ext)s",
    "RetryAttempts": 3,
    "RetryDelaySeconds": 5,
    "ChunkSizeKB": 8,
    "ProgressUpdateIntervalMs": 500,
    "AutoRetryOnError": true,
    "KeepPartialFiles": false
  }
}
```

### User Preferences
- Preferred quality profile
- Download folder organization
- Auto-start downloads
- Notification preferences

## Monitoring & Logging

### Key Metrics Logged
- Download start/complete times
- Transfer speeds
- Error rates
- Retry attempts
- Queue sizes

### Log Examples
```
[INFO] Download started: "Video Title" (ID: 123)
[DEBUG] Progress: 45.2% - 125 MB/250 MB - Speed: 2.5 MB/s
[WARN] Download retry 1/3: Network timeout
[ERROR] Download failed after 3 retries: 403 Forbidden
[INFO] Download completed: "Video Title" - Duration: 00:02:45
```

## Future Enhancements

### Planned Features
1. **Bandwidth Scheduling**: Different speeds for time periods
2. **Smart Retry**: Learn from failure patterns
3. **Partial Download Resume**: Resume interrupted downloads
4. **Download Templates**: Save common configurations
5. **Queue Presets**: Save and load queue configurations

### Performance Improvements
1. **HTTP/3 Support**: Faster transfers
2. **CDN Detection**: Choose fastest server
3. **P2P Downloads**: Torrent support for public content
4. **Hardware Acceleration**: GPU-assisted processing

---

*Last updated: October 2024 | Version 0.2.0-beta*