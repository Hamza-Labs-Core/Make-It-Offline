# Database Schema Design

## Overview
SQLite database with Entity Framework Core for persisting video library, downloads, channels, and playlists.

## Entities

### Video
Primary entity representing a downloaded or queued video.

```csharp
public class Video
{
    public int Id { get; set; }
    public string Url { get; set; }              // Original video URL
    public string Title { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? FilePath { get; set; }        // Local file path after download
    public long? FileSizeBytes { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? Format { get; set; }          // e.g., "mp4", "webm"
    public string? Quality { get; set; }         // e.g., "1080p", "720p"

    // Metadata
    public string? Uploader { get; set; }
    public DateTime? UploadDate { get; set; }
    public long? ViewCount { get; set; }
    public long? LikeCount { get; set; }

    // Download tracking
    public DownloadStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DownloadedAt { get; set; }
    public string? ErrorMessage { get; set; }

    // Relationships
    public int? ChannelId { get; set; }
    public Channel? Channel { get; set; }
    public ICollection<PlaylistVideo> PlaylistVideos { get; set; }
    public ICollection<Tag> Tags { get; set; }
}

public enum DownloadStatus
{
    Queued = 0,
    Downloading = 1,
    Complete = 2,
    Failed = 3,
    Cancelled = 4,
    Paused = 5
}
```

### Channel
Represents a YouTube channel or similar content creator.

```csharp
public class Channel
{
    public int Id { get; set; }
    public string Url { get; set; }              // Channel URL
    public string Name { get; set; }
    public string? ChannelId { get; set; }       // Platform-specific ID (e.g., YouTube channel ID)
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public long? SubscriberCount { get; set; }

    // Subscription settings
    public bool IsSubscribed { get; set; }
    public bool AutoDownload { get; set; }
    public DateTime? LastChecked { get; set; }
    public DateTime CreatedAt { get; set; }

    // Relationships
    public ICollection<Video> Videos { get; set; }
    public ICollection<ChannelPlaylist> Playlists { get; set; }
}
```

### Playlist
Represents a playlist from any supported platform.

```csharp
public class Playlist
{
    public int Id { get; set; }
    public string Url { get; set; }
    public string Name { get; set; }
    public string? PlaylistId { get; set; }      // Platform-specific ID
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }

    // Subscription settings
    public bool IsSubscribed { get; set; }
    public bool AutoDownload { get; set; }
    public DateTime? LastChecked { get; set; }
    public DateTime CreatedAt { get; set; }

    // Relationships
    public int? ChannelId { get; set; }
    public Channel? Channel { get; set; }
    public ICollection<PlaylistVideo> PlaylistVideos { get; set; }
}
```

### PlaylistVideo (Join Table)
Many-to-many relationship between playlists and videos.

```csharp
public class PlaylistVideo
{
    public int PlaylistId { get; set; }
    public Playlist Playlist { get; set; }

    public int VideoId { get; set; }
    public Video Video { get; set; }

    public int Position { get; set; }            // Order in playlist
    public DateTime AddedAt { get; set; }
}
```

### ChannelPlaylist (Join Table)
Many-to-many relationship between channels and playlists.

```csharp
public class ChannelPlaylist
{
    public int ChannelId { get; set; }
    public Channel Channel { get; set; }

    public int PlaylistId { get; set; }
    public Playlist Playlist { get; set; }
}
```

### Tag
For organizing and categorizing videos.

```csharp
public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Color { get; set; }           // Hex color for UI
    public DateTime CreatedAt { get; set; }

    // Relationships
    public ICollection<Video> Videos { get; set; }
}
```

### DownloadHistory
Track download attempts and retries.

```csharp
public class DownloadHistory
{
    public int Id { get; set; }
    public int VideoId { get; set; }
    public Video Video { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DownloadStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public long? BytesDownloaded { get; set; }
    public double? AverageSpeed { get; set; }    // Bytes per second
}
```

## Indexes

For performance optimization:

```csharp
// Video indexes
CREATE INDEX IX_Videos_Url ON Videos(Url);
CREATE INDEX IX_Videos_Status ON Videos(Status);
CREATE INDEX IX_Videos_DownloadedAt ON Videos(DownloadedAt);
CREATE INDEX IX_Videos_ChannelId ON Videos(ChannelId);

// Channel indexes
CREATE INDEX IX_Channels_Url ON Channels(Url);
CREATE INDEX IX_Channels_ChannelId ON Channels(ChannelId);
CREATE INDEX IX_Channels_IsSubscribed ON Channels(IsSubscribed);

// Playlist indexes
CREATE INDEX IX_Playlists_Url ON Playlists(Url);
CREATE INDEX IX_Playlists_PlaylistId ON Playlists(PlaylistId);
CREATE INDEX IX_Playlists_IsSubscribed ON Playlists(IsSubscribed);

// Tag indexes
CREATE INDEX IX_Tags_Name ON Tags(Name);
```

## Migrations Strategy

1. **Initial Migration**: Create all tables
2. **Data Migration**: Convert existing DownloadItems to Video entities
3. **Future Migrations**: Add columns/tables as features expand

## Database Location

- **Development**: `%LOCALAPPDATA%/Make-It-Offline/makeitoffline.db`
- **Production**: Same as development (user's local AppData)
- **Backups**: Automatic backup before migrations

## Notes

- All timestamps use UTC
- File paths are absolute local paths
- URLs are canonical (normalized)
- Soft deletes not needed (hard delete is fine for v1)
- Full-text search on Video.Title and Video.Description (future enhancement)
