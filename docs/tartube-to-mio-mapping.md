# Tartube to Make-It-Offline Field Mapping

**Version**: 1.0  
**Purpose**: Complete mapping specification for importing Tartube data into Make-It-Offline

## Mapping Overview

This document defines how Tartube JSON export fields map to Make-It-Offline database entities.

## Channel Mapping

### Tartube JSON → Make-It-Offline `Channel` Entity

| Tartube Field | MIO Field | Type | Transformation | Notes |
|---------------|-----------|------|----------------|-------|
| `name` | `Name` | string | Direct | Use `nickname` if available, else `name` |
| `url` | `Url` | string | Direct | Required |
| `channelId` | `ChannelId` | string? | Direct | Optional platform ID |
| `description` | `Description` | string? | Direct | Optional |
| `thumbnailUrl` | `ThumbnailUrl` | string? | Direct | Optional |
| `subscriberCount` | `SubscriberCount` | long? | Direct | Optional |
| - | `IsSubscribed` | bool | Default `true` | All imported channels treated as subscribed |
| `autoDownload` | `AutoDownload` | bool | Direct | Default `false` if null |
| `lastChecked` | `LastChecked` | DateTime? | Parse ISO 8601 | Optional |
| - | `CreatedAt` | DateTime | Current timestamp | Set to import time |

**Special Handling:**
- Ignore `downloadDisabled` - user can configure after import
- Ignore `parentDbid` - folder structure not imported initially
- Ignore `rss` - not used in Make-It-Offline

## Playlist Mapping

### Tartube JSON → Make-It-Offline `Playlist` Entity

| Tartube Field | MIO Field | Type | Transformation | Notes |
|---------------|-----------|------|----------------|-------|
| `name` | `Name` | string | Direct | Use `nickname` if available |
| `url` | `Url` | string | Direct | Required |
| `playlistId` | `PlaylistId` | string? | Direct | Optional platform ID |
| `description` | `Description` | string? | Direct | Optional |
| `thumbnailUrl` | `ThumbnailUrl` | string? | Direct | Optional |
| `channelDbid` | `ChannelId` | int? | Map Tartube dbid → MIO Id | Look up imported channel |
| - | `IsSubscribed` | bool | Default `false` | Playlists not auto-subscribed |
| `autoDownload` | `AutoDownload` | bool | Direct | Default `false` if null |
| `lastChecked` | `LastChecked` | DateTime? | Parse ISO 8601 | Optional |
| - | `CreatedAt` | DateTime | Current timestamp | Set to import time |

**Special Handling:**
- `channelDbid`: Must maintain mapping from Tartube dbid to new MIO Id
- If `channelDbid` doesn't exist, set `ChannelId` to null
- Ignore `parentDbid` - folder structure not imported

## Video Mapping

### Tartube JSON → Make-It-Offline `Video` Entity

| Tartube Field | MIO Field | Type | Transformation | Notes |
|---------------|-----------|------|----------------|-------|
| `url` | `Url` | string | Direct | Required |
| `title` | `Title` | string | Direct | Use `title` (nickname), not `name` |
| `description` | `Description` | string? | Direct | Optional |
| `thumbnailUrl` | `ThumbnailUrl` | string? | Direct | Optional |
| `fileName` | `FilePath` | string? | Calculate path | See File Path Logic below |
| `fileSizeBytes` | `FileSizeBytes` | long? | Direct | Optional |
| `duration` | `Duration` | TimeSpan? | Convert seconds → TimeSpan | `TimeSpan.FromSeconds(duration)` |
| - | `Format` | string? | Extract from `fileExtension` | Convert "mp4" → "MP4" |
| - | `Quality` | string? | Default null | Not available in Tartube |
| `uploader` | `Uploader` | string? | Direct | Optional |
| `uploadDate` | `UploadDate` | DateTime? | Parse ISO 8601 or timestamp | Try ISO first, then timestamp |
| `viewCount` | `ViewCount` | long? | Direct | Optional |
| `likeCount` | `LikeCount` | long? | Direct | Optional |
| `isDownloaded` | `Status` | DownloadStatus | Map boolean → enum | See Status Mapping below |
| `channelDbid` | `ChannelId` | int? | Map Tartube dbid → MIO Id | Look up imported channel |
| `downloadDate` | `DownloadedAt` | DateTime? | Parse ISO 8601 or timestamp | Optional |
| - | `CreatedAt` | DateTime | Use `downloadDate` or current | Import timestamp |
| - | `ErrorMessage` | string? | Default null | Not available in Tartube |

**Special Handling:**
- `playlistDbids`: Create `PlaylistVideo` join table entries
- `videoId`: Not stored directly in MIO (embedded in URL)
- Ignore livestream fields (`isLivestream`, `wasLivestream`)
- Ignore `isBlocked` - can be handled by Status
- Ignore `isClip` - not currently supported
- Ignore `index` - can be added later

## Status Mapping

### Tartube `isDownloaded` → Make-It-Offline `DownloadStatus`

| Tartube Condition | MIO Status | Logic |
|-------------------|------------|-------|
| `isDownloaded = true` AND file exists | `Complete` | File verified on disk |
| `isDownloaded = true` BUT file missing | `Failed` | Downloaded but file lost |
| `isDownloaded = false` | `NotStarted`* | Never downloaded |
| `isBlocked = true` | `Failed` | Blocked/unavailable |

*Note: MIO uses "Queued" for active queue, "NotStarted" for library videos

### Status Enum Reference
```csharp
public enum DownloadStatus
{
    Queued,      // In download queue
    Downloading, // Currently downloading
    Complete,    // Successfully downloaded
    Failed,      // Download failed
    Cancelled,   // User cancelled
    Paused       // Download paused
}
```

## File Path Logic

### Determining File Path

Tartube stores files in:
```
{TARTUBE_DATA_DIR}/downloads/{ChannelName}/{fileName}.{ext}
```

**Import Algorithm:**

1. **Get Tartube downloads directory** from user input
2. **Get channel name** from `channelDbid` lookup
3. **Construct potential path**: `{TartubeDownloads}/{ChannelName}/{fileName}`
4. **Check if file exists**:
   - If YES → Store absolute path in `FilePath`, set `Status = Complete`
   - If NO → Set `FilePath = null`, set `Status = Failed` or `NotStarted`

**Example:**
```csharp
// User specifies: C:\Users\John\.local\share\tartube\downloads
// Channel name: "TechChannel"
// File name: "smartphone_review_2024.mp4"

string potentialPath = Path.Combine(
    tartubeDownloadsDir,
    channelName,
    fileName
);

if (File.Exists(potentialPath))
{
    video.FilePath = potentialPath;
    video.Status = DownloadStatus.Complete;
}
else
{
    video.FilePath = null;
    video.Status = DownloadStatus.NotStarted;
}
```

## Relationship Mapping

### ID Mapping Table

During import, maintain a mapping from Tartube dbid → Make-It-Offline Id:

```csharp
Dictionary<int, int> channelIdMapping = new();  // Tartube dbid → MIO Id
Dictionary<int, int> playlistIdMapping = new(); // Tartube dbid → MIO Id
```

**Example:**
```csharp
// Import channel
var channel = new Channel 
{ 
    Url = tartubeChannel.Url,
    Name = tartubeChannel.Nickname ?? tartubeChannel.Name,
    // ... other fields
};
await _channelRepository.AddAsync(channel);

// Store mapping
channelIdMapping[tartubeChannel.Dbid] = channel.Id;

// Later, when importing video
var video = new Video
{
    Url = tartubeVideo.Url,
    Title = tartubeVideo.Title,
    // Map channel relationship
    ChannelId = tartubeVideo.ChannelDbid.HasValue 
        ? channelIdMapping.GetValueOrDefault(tartubeVideo.ChannelDbid.Value)
        : null
};
```

### Playlist-Video Relationships

For each video with `playlistDbids`:

```csharp
foreach (var tartubePlaylistDbid in tartubeVideo.PlaylistDbids)
{
    if (playlistIdMapping.TryGetValue(tartubePlaylistDbid, out int mioPlaylistId))
    {
        var playlistVideo = new PlaylistVideo
        {
            PlaylistId = mioPlaylistId,
            VideoId = video.Id,
            Position = tartubeVideo.Index ?? 0
        };
        _context.PlaylistVideos.Add(playlistVideo);
    }
}
```

## Data Type Conversions

### DateTime Conversions

**ISO 8601 String → DateTime:**
```csharp
DateTime? ParseDateTime(string? isoString)
{
    if (string.IsNullOrEmpty(isoString))
        return null;
    
    if (DateTime.TryParse(isoString, out var result))
        return result;
    
    return null;
}
```

**Unix Timestamp → DateTime:**
```csharp
DateTime? FromUnixTimestamp(long? timestamp)
{
    if (!timestamp.HasValue)
        return null;
    
    return DateTimeOffset.FromUnixTimeSeconds(timestamp.Value).DateTime;
}
```

**Combined (try both):**
```csharp
DateTime? ParseDateTimeFallback(string? isoString, long? timestamp)
{
    return ParseDateTime(isoString) ?? FromUnixTimestamp(timestamp);
}
```

### Duration Conversion

**Seconds (int) → TimeSpan:**
```csharp
TimeSpan? ConvertDuration(int? seconds)
{
    return seconds.HasValue ? TimeSpan.FromSeconds(seconds.Value) : null;
}
```

### URL Validation

**Validate URLs:**
```csharp
bool IsValidUrl(string? url)
{
    if (string.IsNullOrWhiteSpace(url))
        return false;
    
    return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
        && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
}
```

## Edge Cases

### 1. Missing Required Fields

**Channel without URL:**
- Skip channel, log warning
- Don't import videos from this channel

**Video without URL:**
- Skip video, log warning

### 2. Invalid URLs

**Malformed URL:**
- Try to import anyway (may be local file)
- Log warning

### 3. Duplicate Detection

**Check for existing entries:**
```csharp
// Before importing channel
var existingChannel = await _channelRepository.GetByUrlAsync(channel.Url);
if (existingChannel != null)
{
    // Skip or update based on user preference
    if (importOptions.SkipDuplicates)
        continue;
    else
        // Update existing
}
```

### 4. Orphaned Videos

**Video references non-existent channel:**
- Set `ChannelId = null`
- Import video anyway
- Log warning

### 5. File Path Issues

**File doesn't exist:**
- Set `FilePath = null`
- Set `Status = NotStarted`
- User can re-download

**Invalid characters in path:**
- Sanitize path
- Try multiple variations

### 6. Circular References

Tartube may have complex folder structures. During import:
- Ignore folder structure initially
- Import all channels/playlists at top level
- User can organize after import

## Validation Summary

### Pre-Import Validation
- ✅ JSON schema version is "1.0"
- ✅ JSON source is "tartube"
- ✅ All required fields present
- ✅ URLs are valid or null
- ✅ Timestamps are valid or null

### During Import Validation
- ✅ No duplicate URLs (based on user preference)
- ✅ Referenced dbids exist
- ✅ File paths are accessible
- ✅ Data types are correct

### Post-Import Validation
- ✅ All relationships created
- ✅ Playlist-Video links established
- ✅ Statistics accurate

## Import Statistics

Track and report:
- Channels: attempted, imported, skipped, failed
- Playlists: attempted, imported, skipped, failed
- Videos: attempted, imported, skipped, failed
- Files: found, missing
- Relationships: created
- Warnings: count
- Errors: count
- Duration: total time
