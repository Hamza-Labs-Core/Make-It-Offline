# Video Player Integration Documentation

## Overview

This document describes the complete video player integration for Make-It-Offline, implemented using LibVLCSharp for cross-platform video playback with comprehensive watch history tracking.

## Architecture

### Technology Stack

- **LibVLCSharp 3.9.4** - .NET wrapper for LibVLC media player
- **LibVLCSharp.Avalonia 3.9.4** - Avalonia UI integration
- **VideoLAN.LibVLC.Windows 3.0.21** - Native LibVLC libraries
- **Entity Framework Core 9.0.9** - Database ORM for watch history

### Key Components

1. **Video Player Service** (`VideoPlayerService.cs`)
   - Wrapper around LibVLC MediaPlayer
   - Handles playback state, events, and controls
   - Provides hardware acceleration support
   - Thread-safe position tracking

2. **Watch History System**
   - `WatchHistory` entity - Tracks playback progress per video
   - `WatchHistoryRepository` - Database operations
   - Automatic position saving every 5 seconds
   - Auto-mark as watched at 90% completion

3. **UI Components**
   - `VideoPlayerViewModel` - MVVM pattern with CommunityToolkit
   - `VideoPlayerView.axaml` - Modern player UI with controls
   - Keyboard shortcuts for all major operations

## Features Implemented

### Core Playback Features

- ✅ Play/Pause/Stop controls
- ✅ Seek forward/backward (10s increments)
- ✅ Timeline scrubbing with slider
- ✅ Volume control with mute toggle
- ✅ Playback speed control (0.5x - 4x)
- ✅ Fullscreen mode
- ✅ Multiple audio track support
- ✅ Multiple subtitle track support
- ✅ Hardware acceleration (DXVA, VA-API)

### Watch History Features

- ✅ Automatic position tracking (every 5 seconds)
- ✅ Resume playback from last position
- ✅ Percentage completion tracking
- ✅ Watch/Unwatched status management
- ✅ Total watch time accumulation
- ✅ Play count tracking
- ✅ Playback speed preference saving

### UI/UX Features

- ✅ Modern dark-themed player controls
- ✅ Loading indicator
- ✅ Error handling with user-friendly messages
- ✅ Time display (current/duration)
- ✅ Progress bar with percentage
- ✅ Keyboard shortcuts (15+ shortcuts)
- ✅ Control auto-hide on inactivity (planned)

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| `Space` | Play/Pause toggle |
| `Left Arrow` | Seek backward 10 seconds |
| `Right Arrow` | Seek forward 10 seconds |
| `Up Arrow` | Increase volume 5% |
| `Down Arrow` | Decrease volume 5% |
| `M` | Toggle mute |
| `F` | Toggle fullscreen |
| `Escape` | Exit fullscreen |
| `0-9` | Jump to 0-90% position |

## Database Schema

### WatchHistory Table

```sql
CREATE TABLE WatchHistories (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    VideoId INTEGER NOT NULL,
    LastPositionSeconds REAL NOT NULL,
    PercentComplete REAL NOT NULL,
    LastWatchedAt DATETIME NOT NULL,
    CreatedAt DATETIME NOT NULL,
    IsWatched INTEGER NOT NULL,
    LastPlaybackSpeed REAL NOT NULL,
    TotalWatchTimeSeconds REAL NOT NULL,
    PlayCount INTEGER NOT NULL,
    FOREIGN KEY (VideoId) REFERENCES Videos(Id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IX_WatchHistories_VideoId ON WatchHistories(VideoId);
CREATE INDEX IX_WatchHistories_LastWatchedAt ON WatchHistories(LastWatchedAt);
CREATE INDEX IX_WatchHistories_IsWatched ON WatchHistories(IsWatched);
CREATE INDEX IX_WatchHistories_IsWatched_LastWatchedAt ON WatchHistories(IsWatched, LastWatchedAt);
```

## API Reference

### IVideoPlayerService

```csharp
public interface IVideoPlayerService : IDisposable
{
    // Properties
    PlayerState State { get; }
    double Position { get; }
    double Duration { get; }
    double Volume { get; set; }
    bool IsMuted { get; set; }
    double PlaybackSpeed { get; set; }
    bool IsFullscreen { get; set; }
    int SelectedAudioTrack { get; set; }
    int SelectedSubtitleTrack { get; set; }

    // Events
    event EventHandler<PlayerStateChangedEventArgs>? StateChanged;
    event EventHandler<PositionChangedEventArgs>? PositionChanged;
    event EventHandler<PlayerErrorEventArgs>? ErrorOccurred;
    event EventHandler<MediaLoadedEventArgs>? MediaLoaded;
    event EventHandler? EndReached;

    // Methods
    void LoadMedia(string filePath);
    void Play();
    void Pause();
    void Stop();
    void Seek(double positionSeconds);
    void SeekRelative(double deltaSeconds);
    void TogglePlayPause();
    void ToggleMute();
    void ToggleFullscreen();
    object? GetNativePlayer();
}
```

### IWatchHistoryRepository

```csharp
public interface IWatchHistoryRepository
{
    Task<WatchHistory?> GetByVideoIdAsync(int videoId);
    Task<List<WatchHistory>> GetContinueWatchingAsync(bool includeWatched = false, int limit = 20);
    Task<List<WatchHistory>> GetRecentlyWatchedAsync(int days = 7, int limit = 50);
    Task<WatchHistory> UpsertAsync(WatchHistory watchHistory);
    Task UpdatePositionAsync(int videoId, double positionSeconds, double durationSeconds, double playbackSpeed = 1.0);
    Task SetWatchedAsync(int videoId, bool isWatched);
    Task DeleteAsync(int videoId);
    Task<WatchStatistics> GetStatisticsAsync();
}
```

## Usage Examples

### Loading and Playing a Video

```csharp
// Create services (normally done via DI)
var playerService = new VideoPlayerService(logger);
var watchHistoryRepo = new WatchHistoryRepository(dbContext, logger);
var viewModel = new VideoPlayerViewModel(playerService, watchHistoryRepo, logger);

// Load video
var video = await videoRepository.GetByIdAsync(videoId);
await viewModel.LoadVideoAsync(video);

// Player will automatically:
// - Load the video file
// - Restore last playback position if exists
// - Start tracking watch history
```

### Tracking Watch Progress

```csharp
// Automatic tracking
// - Position updates every 5 seconds while playing
// - Saves to database asynchronously
// - Auto-marks as watched at 90%+ completion

// Manual control
await viewModel.MarkAsWatchedCommand.ExecuteAsync(null);
await viewModel.MarkAsUnwatchedCommand.ExecuteAsync(null);
```

### Getting Continue Watching List

```csharp
// Get in-progress videos
var continueWatching = await watchHistoryRepo.GetContinueWatchingAsync(
    includeWatched: false,
    limit: 20
);

// Videos are ordered by LastWatchedAt DESC
foreach (var history in continueWatching)
{
    Console.WriteLine($"{history.Video.Title} - {history.PercentComplete:F1}%");
}
```

## Testing

### Unit Tests

- **VideoPlayerServiceTests.cs** - 11 tests covering player initialization, state management, and error handling
- **WatchHistoryRepositoryTests.cs** - 11 tests covering CRUD operations and watch statistics

### Test Coverage

- Player service initialization
- Media loading validation
- Position tracking
- Watch status management
- Continue watching queries
- Recently watched queries
- Statistics calculation
- Disposal and cleanup

### Running Tests

```bash
# Run all player-related tests
dotnet test --filter "FullyQualifiedName~VideoPlayerService"
dotnet test --filter "FullyQualifiedName~WatchHistory"

# All tests passed: 22/22 ✅
```

## Performance Considerations

### Optimization Strategies

1. **Position Update Throttling**
   - Position saved every 5 seconds (not every frame)
   - Prevents excessive database writes
   - Background thread for I/O operations

2. **Hardware Acceleration**
   - LibVLC automatically uses DXVA (Windows), VA-API (Linux)
   - Significantly reduces CPU usage for video decoding
   - Supports 4K/8K video playback

3. **Database Indexing**
   - Unique index on VideoId for fast lookups
   - Composite indexes for "Continue Watching" queries
   - Optimized for 100k+ video libraries

4. **Memory Management**
   - Proper disposal of LibVLC resources
   - Timer cleanup on view disposal
   - Event handler detachment

## Known Limitations

1. **LibVLC Platform Support**
   - Windows: Full support via VideoLAN.LibVLC.Windows
   - Linux: Requires system LibVLC installation
   - macOS: Requires VideoLAN.LibVLC.Mac package (not installed)

2. **Advanced Features Not Implemented**
   - Picture-in-Picture mode (Avalonia limitation)
   - Video filters/effects
   - Live stream recording
   - Playlist auto-advance (can be added)

3. **Testing Limitations**
   - Unit tests skip LibVLC initialization if not available
   - Integration tests require actual video files
   - No mock for native LibVLC player

## Future Enhancements

### Planned Features

1. **Continue Watching UI**
   - Dedicated view for resuming videos
   - Thumbnail preview with progress overlay
   - Quick resume from library

2. **Advanced Playback**
   - Frame-by-frame stepping
   - A-B loop repeat
   - Equalizer controls
   - Video/audio sync adjustment

3. **Statistics Dashboard**
   - Total watch time graphs
   - Most-watched videos
   - Watch history timeline
   - Export watch data

4. **Smart Features**
   - Auto-skip intro/outro detection
   - Remember subtitle/audio preferences per channel
   - Playback speed per video type
   - Auto-delete watched videos

## Integration Points

### Adding Player to Library View

```xaml
<!-- In LibraryView.axaml -->
<Button Content="Play"
        Command="{Binding PlayVideoCommand}"
        CommandParameter="{Binding SelectedVideo}" />
```

```csharp
// In LibraryViewModel.cs
[RelayCommand]
private async Task PlayVideo(Video video)
{
    var playerWindow = new VideoPlayerWindow();
    var viewModel = new VideoPlayerViewModel(_playerService, _watchHistoryRepo, _logger);
    playerWindow.DataContext = viewModel;

    await viewModel.LoadVideoAsync(video);
    playerWindow.Show();
}
```

### Double-Click to Play

```csharp
// In LibraryView.axaml.cs
private async void OnVideoDoubleClick(object sender, RoutedEventArgs e)
{
    if (DataContext is LibraryViewModel vm && vm.SelectedVideo != null)
    {
        await vm.PlayVideoCommand.ExecuteAsync(vm.SelectedVideo);
    }
}
```

## Troubleshooting

### Common Issues

**Issue**: "Failed to initialize video player. LibVLC may not be installed."
- **Solution**: Install VideoLAN.LibVLC.Windows package or system LibVLC
- **Linux**: `sudo apt install vlc libvlc-dev`
- **macOS**: `brew install --cask vlc`

**Issue**: "Video file not found" error
- **Solution**: Verify Video.FilePath exists and is accessible
- Check file permissions
- Ensure file hasn't been moved/deleted

**Issue**: Black screen but audio plays
- **Solution**: Update graphics drivers
- Disable hardware acceleration (add `--no-video-title-show` to LibVLC args)
- Try different video format

## Dependencies

```xml
<PackageReference Include="LibVLCSharp" Version="3.9.4" />
<PackageReference Include="LibVLCSharp.Avalonia" Version="3.9.4" />
<PackageReference Include="VideoLAN.LibVLC.Windows" Version="3.0.21" />
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.1" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="9.0.9" />
```

## License & Credits

- **LibVLCSharp**: LGPL-2.1
- **VideoLAN LibVLC**: GPL-2.0
- **Make-It-Offline**: MIT License

## Support

For issues or questions:
1. Check existing GitHub issues
2. Review LibVLCSharp documentation: https://code.videolan.org/videolan/LibVLCSharp
3. Create new issue with:
   - OS and .NET version
   - LibVLC version
   - Error messages/logs
   - Steps to reproduce
