# Logging Guide for Make-It-Offline

This document explains the comprehensive logging strategy implemented in Make-It-Offline for debugging, monitoring, and Splunk integration.

## Overview

Make-It-Offline implements **per-file logging** for all import and file scanning operations. Every video, channel, and playlist operation is logged with detailed context for complete traceability.

## Log Levels

- **DEBUG**: Detailed diagnostic information (duplicate detection, not-downloaded videos)
- **INFO**: General operations (successful imports/matches, progress updates)
- **WARN**: Issues that don't prevent operation (missing URLs, file not found)
- **ERROR**: Failures that prevent operation (import failures, database errors)

## Import Operations Logging

### Channel Import

Every channel import logs:
```
LogInformation: "Imported channel: {Name} (ID: {Id})"
LogWarning: "Skipping channel {ChannelId} ({ChannelName}): No URL available"
LogDebug: "Skipping duplicate channel: {Name}"
LogError: "Failed to import channel {Name}"
```

### Playlist Import

Every playlist import logs:
```
LogInformation: "Imported playlist: {Name} (ID: {Id})"
LogWarning: "Skipping playlist {PlaylistId} ({PlaylistName}): No URL available"
LogDebug: "Skipping duplicate playlist: {Name}"
LogError: "Failed to import playlist {Name}"
```

### Video Import (Most Detailed)

**Every video** imported gets logged with one of these patterns:

#### Videos WITH Files (Status = Complete)
```csharp
LogInformation: "Video imported WITH file: VideoId={VideoId}, Title=\"{Title}\", FilePath=\"{Path}\", ParentType={ParentType}, ParentName=\"{ParentName}\""
```

Example:
```
[INFO] Video imported WITH file: VideoId=12345, Title="How to Use yt-dlp", FilePath="C:\Videos\channel1\how-to-use-yt-dlp.mp4", ParentType=channel, ParentName="TechTutorials"
```

#### Videos WITHOUT Files (Marked as downloaded in Tartube but file missing)
```csharp
LogWarning: "Video imported WITHOUT file: VideoId={VideoId}, Title=\"{Title}\", TartubeId={TartubeId}, ParentType={ParentType}, ParentName=\"{ParentName}\""
```

Example:
```
[WARN] Video imported WITHOUT file: VideoId=12346, Title="Missing Video Tutorial", TartubeId=abc-123, ParentType=channel, ParentName="TechTutorials"
```

#### Videos Not Downloaded in Tartube
```csharp
LogDebug: "Video imported (not downloaded in Tartube): VideoId={VideoId}, Title=\"{Title}\""
```

#### Videos Skipped (No URL)
```csharp
LogWarning: "Skipping video {VideoId} ({VideoName}) from {ParentType} {ParentId} ({ParentName}): No URL available"
```

### Progress Logging

Every 1000 videos:
```
LogInformation: "Import progress: {Count}/{Total} videos processed"
```

## File Scanner Operations Logging

The File Scanner tool logs **every single file match attempt**:

### Successful Match
```csharp
LogInformation: "File matched: VideoId={VideoId}, Title=\"{Title}\", FilePath=\"{Path}\", FileSize={Size}"
```

Example:
```
[INFO] File matched: VideoId=12345, Title="How to Use yt-dlp", FilePath="\\home-nas\Originals\Backup\Youtube\channel1\how-to-use-yt-dlp.mp4", FileSize=52428800
```

### Failed Match
```csharp
LogWarning: "File NOT matched: VideoId={VideoId}, Title=\"{Title}\", Url={Url}"
```

Example:
```
[WARN] File NOT matched: VideoId=12346, Title="Missing Video Tutorial", Url=https://youtube.com/watch?v=abc123
```

### Scan Summary
```
LogInformation: "Found {Count} videos without file paths"
LogInformation: "Found {Count} video files in directory"
LogInformation: "Successfully matched and saved {Count} videos"
```

## Structured Logging for Splunk

All logs use **structured logging** with key-value pairs for easy querying in Splunk:

### Search by Video ID
```spl
index=main VideoId=12345
```

### Find All Videos WITHOUT Files
```spl
index=main "Video imported WITHOUT file"
```

### Find All Videos WITH Files from a Specific Channel
```spl
index=main "Video imported WITH file" ParentName="TechTutorials"
```

### Find File Match Failures
```spl
index=main "File NOT matched"
```

### Track Import Progress
```spl
index=main "Import progress"
```

### Find Videos by File Extension
```spl
index=main FilePath="*.mkv"
```

## Log File Location

Two logs are written to `%LOCALAPPDATA%\Make-It-Offline\logs\` (on Linux and macOS, the app's local data folder):

| File | What it holds |
|------|---------------|
| `app-YYYYMMDD.log` | The app log: startup steps and how long each took, freezes of the window ("The window is not responding … while: <step>"), warnings and errors with their type and stack trace. Text values such as addresses, titles, channel and file names and folders are replaced by `‹hidden›`, and so are paths and addresses inside error messages. It can be shared to find out why the app is slow, freezes or fails. |
| `makeitoffline-YYYYMMDD.log` | The full log: the same events with every detail, including downloads, yt-dlp output, titles, addresses and paths. "Copy log" in the app copies this one. |

Both keep 30 days, at most 10 MB a file.

## Splunk Integration

Logs are also sent to Splunk in real-time via HTTP Event Collector (HEC):

- **Endpoint**: `https://192.168.50.24:8088/services/collector/event`
- **Index**: `main`
- **Sourcetype**: `_json`

### Splunk Queries

#### Count Videos by Import Status
```spl
index=main sourcetype=_json
| stats count by log_level
```

#### Videos Missing Files by Channel
```spl
index=main "Video imported WITHOUT file" ParentType=channel
| stats count by ParentName
| sort -count
```

#### File Match Success Rate
```spl
index=main ("File matched" OR "File NOT matched")
| stats count by _raw
| eval status=if(like(_raw, "%matched:%"), "Success", "Failure")
| stats count by status
```

#### Top 10 Largest Files Imported
```spl
index=main "File matched" FileSize=*
| sort -FileSize
| head 10
| table Title, FilePath, FileSize
```

## Best Practices

1. **Always check logs first** when debugging import or file scanning issues
2. **Use structured fields** (VideoId, Title, FilePath) for precise Splunk queries
3. **Monitor WARNING logs** to identify videos missing files
4. **Review ERROR logs** for failed operations requiring attention
5. **Track progress** using INFO logs during long-running operations

## Feedback Loop

The comprehensive logging enables a **feedback loop**:

1. **Import videos** → Logs show which files are missing
2. **Check logs** → Identify patterns in missing files
3. **Run file scanner** → Logs show match attempts
4. **Analyze results** → Use Splunk to understand coverage
5. **Iterate** → Re-run scanner or adjust matching logic

## Example Log Analysis Session

### 1. Import Tartube Database
```bash
# Run import
dotnet run -- import tartube.json --downloads-path "\\home-nas\Originals\Backup\Youtube"

# Check results
tail -f %LOCALAPPDATA%\Make-It-Offline\logs\makeitoffline-20250116.log
```

### 2. Analyze in Splunk
```spl
# How many videos are missing files?
index=main "Video imported WITHOUT file"
| stats count

# Which channels have the most missing files?
index=main "Video imported WITHOUT file"
| stats count by ParentName
| sort -count
```

### 3. Run File Scanner
```bash
# Launch app, open File Scanner from menu
# Set path: \\home-nas\Originals\Backup\Youtube
# Click "Start Scan"
```

### 4. Check Match Results
```spl
# File scanner match rate
index=main ("File matched" OR "File NOT matched")
| stats count(eval(match(_raw, "File matched:"))) as matched,
         count(eval(match(_raw, "File NOT matched:"))) as not_matched
| eval match_rate=round(matched/(matched+not_matched)*100, 2)
```

## Troubleshooting

### No logs appearing in Splunk

Check:
1. HEC token is valid
2. Splunk server is accessible
3. Network share has correct permissions
4. App is running with admin privileges

### Too many logs

Adjust log level in `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "MakeItOffline": "Warning"  // Reduce verbosity
    }
  }
}
```

### Missing parent context in logs

Parent context is only available when:
- Video is inside a channel or playlist
- The parent was successfully identified during import
- The Tartube export has proper hierarchy (db_dict structure)

---

**Note**: This logging strategy provides complete traceability for all 105,286+ imported videos, enabling detailed analysis and debugging through both file logs and Splunk queries.
