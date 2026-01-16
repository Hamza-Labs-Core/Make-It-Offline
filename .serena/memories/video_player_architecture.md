# Video Player Architecture for Make-It-Offline

## Document Status
- **Created**: 2025-12-21
- **Author**: Claude Code (Opus 4.5)
- **Version**: 1.0
- **Status**: Architecture Decision Record

---

## Executive Summary

The Make-It-Offline project already has a **fully functional video player implementation using LibVLCSharp**. This document validates that decision, provides an analysis of alternatives, and recommends enhancements for Wave 3A.

**Recommendation: Continue with LibVLCSharp** - The current implementation is well-architected and should be enhanced rather than replaced.

---

## 1. Current Implementation Review

### 1.1 Existing Architecture

The video player is implemented across four key files:

```
src/MakeItOffline/
├── Services/
│   ├── IVideoPlayerService.cs      # Interface (141 lines)
│   └── VideoPlayerService.cs       # LibVLC implementation (427 lines)
├── ViewModels/
│   └── VideoPlayerViewModel.cs     # MVVM ViewModel (354 lines)
└── Views/
    ├── VideoPlayerView.axaml       # XAML UI (244 lines)
    └── VideoPlayerView.axaml.cs    # Code-behind (175 lines)
```

### 1.2 Current Features Implemented

**IVideoPlayerService Interface:**
- State management (Idle, Loading, Playing, Paused, Stopped, Error)
- Position/Duration tracking
- Volume control (0.0 - 1.0 range)
- Mute toggle
- Playback speed (0.25x - 4.0x)
- Fullscreen toggle
- Audio/Subtitle track selection
- Event system (StateChanged, PositionChanged, ErrorOccurred, MediaLoaded, EndReached)

**VideoPlayerService (LibVLC Implementation):**
- LibVLC initialization with custom options (--no-xlib, caching settings)
- MediaPlayer creation and management
- Position timer with 500ms throttling
- Comprehensive logging via ILoggerService
- Proper disposal pattern

**VideoPlayerViewModel:**
- Full MVVM implementation using CommunityToolkit.Mvvm
- RelayCommands for all player actions
- Watch history integration (IWatchHistoryRepository)
- Auto-save position every 5 seconds
- Resume playback from last position
- Keyboard shortcut state management

**VideoPlayerView (UI):**
- LibVLCSharp.Avalonia VideoView integration
- Progress slider with seek functionality
- Speed presets (0.5x, 0.75x, 1x, 1.25x, 1.5x, 2x)
- Volume slider with mute button
- Fullscreen toggle
- Loading indicator overlay
- Error display with message
- Keyboard shortcuts:
  - Space: Play/Pause
  - Left/Right: Seek 10s
  - Up/Down: Volume
  - M: Mute
  - F: Fullscreen
  - 0-9: Seek to percentage

### 1.3 Current Dependencies

```xml
<PackageReference Include="LibVLCSharp" Version="3.9.4" />
<PackageReference Include="LibVLCSharp.Avalonia" Version="3.9.4" />
<PackageReference Include="VideoLAN.LibVLC.Windows" Version="3.0.21" />
```

---

## 2. Technology Evaluation

### 2.1 Option A: LibVLCSharp (CURRENT - RECOMMENDED)

**Pros:**
- Already implemented and working
- Best format support (plays virtually anything)
- Hardware acceleration
- Cross-platform (Windows, macOS, Linux, iOS, Android)
- Active development and community
- Native Avalonia control available
- Subtitle/audio track support built-in
- Network streaming support

**Cons:**
- Larger bundle size (~100-200MB depending on platform)
- Requires distributing native libraries
- LGPL license (must link dynamically)

**Bundle Size Impact:**
- Windows: ~100MB (libvlc.dll + plugins)
- macOS: ~120MB
- Linux: Uses system VLC (0MB additional if installed)

**Licensing:** LGPL-2.1 - Safe for commercial use when dynamically linked

### 2.2 Option B: mpv.net / Mpv.NET

**Pros:**
- Excellent format support
- Lightweight compared to VLC
- Good performance
- Popular in media applications

**Cons:**
- No official Avalonia integration
- Would require custom rendering pipeline
- Less mature .NET wrappers
- GPL license (more restrictive)
- Would require complete rewrite of current implementation

**Bundle Size:** ~50-80MB

**Licensing:** GPL-2.0+ - Requires open-sourcing if distributed

### 2.3 Option C: Native Avalonia Media Controls

Avalonia does not currently have built-in video playback controls. There is no MediaElement equivalent.

**Status:** Not viable without significant custom work

### 2.4 Option D: FFmpeg-based Custom Player

**Pros:**
- Maximum control
- Smallest possible footprint
- LGPL license

**Cons:**
- Enormous development effort
- Frame rendering complexity
- Audio synchronization challenges
- Hardware acceleration complexity

**Verdict:** Not recommended due to effort vs. benefit

### 2.5 Evaluation Matrix

| Criteria              | LibVLCSharp | mpv.NET | Native | FFmpeg |
|-----------------------|-------------|---------|--------|--------|
| Already Implemented   | YES         | No      | No     | No     |
| Format Support        | Excellent   | Excellent | N/A  | Good   |
| Avalonia Integration  | Native      | Custom  | N/A    | Custom |
| Bundle Size           | Large       | Medium  | N/A    | Small  |
| License               | LGPL        | GPL     | N/A    | LGPL   |
| Development Effort    | None        | High    | Very High | Extreme |
| Hardware Acceleration | Yes         | Yes     | N/A    | Custom |

---

## 3. Recommendation

### Decision: Continue with LibVLCSharp

**Rationale:**

1. **Already Working**: The current implementation is complete and functional
2. **Best Format Support**: VLC plays virtually any video format
3. **Cross-Platform Ready**: LibVLCSharp supports all target platforms
4. **Active Maintenance**: Regular updates from VideoLAN
5. **Time to Market**: No rewrite needed; focus on enhancements

### Trade-offs Accepted:

- Larger bundle size (~100MB) - Acceptable for a desktop application
- Native library distribution - Required anyway for yt-dlp/FFmpeg

---

## 4. Component Architecture

### 4.1 Current Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│                          View Layer                              │
├─────────────────────────────────────────────────────────────────┤
│  VideoPlayerView.axaml                                          │
│  ├── vlc:VideoView (LibVLCSharp.Avalonia)                       │
│  ├── Progress Slider                                            │
│  ├── Speed Controls                                             │
│  └── Volume/Fullscreen Controls                                 │
│                                                                  │
│  VideoPlayerView.axaml.cs                                        │
│  ├── Keyboard Event Handling                                    │
│  └── MediaPlayer Binding to VideoView                           │
└───────────────────────────────┬─────────────────────────────────┘
                                │ DataContext
                                ▼
┌─────────────────────────────────────────────────────────────────┐
│                       ViewModel Layer                            │
├─────────────────────────────────────────────────────────────────┤
│  VideoPlayerViewModel                                            │
│  ├── Observable Properties (Position, Volume, State, etc.)      │
│  ├── RelayCommands (Play, Pause, Seek, etc.)                    │
│  ├── Watch History Integration                                   │
│  └── Event Handling (State changes, Position updates)           │
└───────────────────────────────┬─────────────────────────────────┘
                                │ DI Injection
                                ▼
┌─────────────────────────────────────────────────────────────────┐
│                       Service Layer                              │
├─────────────────────────────────────────────────────────────────┤
│  IVideoPlayerService (Interface)                                 │
│  ├── Properties: State, Position, Duration, Volume, etc.        │
│  ├── Methods: LoadMedia, Play, Pause, Seek, etc.                │
│  └── Events: StateChanged, PositionChanged, etc.                │
│                                                                  │
│  VideoPlayerService (LibVLC Implementation)                      │
│  ├── LibVLC Instance Management                                  │
│  ├── MediaPlayer Lifecycle                                       │
│  ├── Position Timer (500ms throttle)                             │
│  └── Event Dispatching                                           │
└───────────────────────────────┬─────────────────────────────────┘
                                │ P/Invoke
                                ▼
┌─────────────────────────────────────────────────────────────────┐
│                      Native Layer                                │
├─────────────────────────────────────────────────────────────────┤
│  LibVLC Native Libraries                                         │
│  ├── libvlc.dll / libvlc.dylib / libvlc.so                      │
│  └── VLC Plugins (codecs, demuxers, etc.)                       │
└─────────────────────────────────────────────────────────────────┘
```

### 4.2 Data Flow

```
User Action (Click/Keyboard)
         │
         ▼
   View (Event Handler)
         │
         ▼
   ViewModel (Command)
         │
         ▼
   IVideoPlayerService.Method()
         │
         ▼
   LibVLC MediaPlayer
         │
         ▼
   Event Callback (Playing/Paused/etc.)
         │
         ▼
   VideoPlayerService.Event
         │
         ▼
   ViewModel.OnEvent()
         │
         ▼
   Property Change Notification
         │
         ▼
   View Update (via Binding)
```

---

## 5. Key Interfaces and Classes

### 5.1 Existing Interfaces (No Changes Needed)

**IVideoPlayerService** - Well-designed, covers all requirements:
- State management
- Playback control
- Media loading
- Track selection
- Event system

### 5.2 Recommended Additional Components for Wave 3A

#### 5.2.1 IMediaThumbnailService (New)

```csharp
public interface IMediaThumbnailService
{
    /// <summary>
    /// Extract a thumbnail at a specific position
    /// </summary>
    Task<byte[]?> GetThumbnailAsync(string filePath, TimeSpan position, int width, int height);
    
    /// <summary>
    /// Generate preview thumbnails for hover scrubbing
    /// </summary>
    Task<IReadOnlyList<ThumbnailFrame>> GeneratePreviewsAsync(
        string filePath, 
        int thumbnailCount, 
        int width, 
        int height,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}

public record ThumbnailFrame(TimeSpan Position, byte[] ImageData);
```

#### 5.2.2 IChapterService (New)

```csharp
public interface IChapterService
{
    /// <summary>
    /// Get chapters from video metadata
    /// </summary>
    Task<IReadOnlyList<Chapter>> GetChaptersAsync(string filePath);
    
    /// <summary>
    /// Get chapters from SponsorBlock API
    /// </summary>
    Task<IReadOnlyList<Chapter>> GetSponsorBlockChaptersAsync(string videoId);
}

public record Chapter(string Title, TimeSpan Start, TimeSpan End, ChapterType Type);

public enum ChapterType
{
    Default,
    Sponsor,
    Intro,
    Outro,
    SelfPromo,
    MusicOfftopic
}
```

#### 5.2.3 IPlaylistPlayerService (New)

```csharp
public interface IPlaylistPlayerService
{
    IVideoPlayerService PlayerService { get; }
    IReadOnlyList<Video> Playlist { get; }
    int CurrentIndex { get; }
    bool IsShuffleEnabled { get; set; }
    RepeatMode RepeatMode { get; set; }
    
    void SetPlaylist(IEnumerable<Video> videos, int startIndex = 0);
    void PlayNext();
    void PlayPrevious();
    void PlayAt(int index);
    
    event EventHandler<PlaylistChangedEventArgs>? PlaylistChanged;
}

public enum RepeatMode { None, One, All }
```

---

## 6. Wave 3A Implementation Steps

### Phase 1: Core Enhancements (Week 1-2)

**Step 1.1: Add Cross-Platform LibVLC Packages**
```xml
<!-- Add to .csproj for cross-platform support -->
<PackageReference Include="VideoLAN.LibVLC.Mac" Version="3.0.21" 
    Condition="$([MSBuild]::IsOSPlatform('OSX'))" />
<PackageReference Include="VideoLAN.LibVLC.Linux" Version="3.0.21" 
    Condition="$([MSBuild]::IsOSPlatform('Linux'))" />
```

**Step 1.2: Improve Error Handling**
- Add VLC installation check on startup
- Provide download links when VLC not found
- Add codec error detection and user guidance

**Step 1.3: Add Mini Player Mode**
- Create MiniPlayerView with compact controls
- Implement picture-in-picture style window
- Add minimize-to-mini-player functionality

### Phase 2: Enhanced UI (Week 2-3)

**Step 2.1: Thumbnail Preview on Seek**
- Implement IMediaThumbnailService using FFmpeg
- Add thumbnail strip generation for videos
- Display thumbnail on slider hover

**Step 2.2: Chapter Support**
- Implement chapter markers on progress bar
- Add chapter navigation dropdown
- Integrate SponsorBlock API for skip segments

**Step 2.3: Improved Controls**
- Add gesture support (swipe to seek, pinch to zoom)
- Add double-tap to seek (YouTube-style)
- Add picture-in-picture mode

### Phase 3: Playlist Integration (Week 3-4)

**Step 3.1: Playlist Player Service**
- Implement IPlaylistPlayerService
- Add shuffle algorithm
- Add repeat modes

**Step 3.2: Queue Integration**
- Connect video player to library queue
- Add "Play All" functionality
- Add continuous playback mode

### Phase 4: Testing and Polish (Week 4)

**Step 4.1: Unit Tests**
- Test VideoPlayerService lifecycle
- Test ViewModel state transitions
- Mock LibVLC for testing

**Step 4.2: Integration Tests**
- Test with various video formats
- Test subtitle rendering
- Test audio track switching

---

## 7. Risk Assessment

### 7.1 Identified Risks

| Risk | Probability | Impact | Mitigation |
|------|-------------|--------|------------|
| LibVLC installation issues | Medium | High | Add detection and guidance |
| Cross-platform rendering bugs | Medium | Medium | Test on all platforms |
| Memory leaks on long playback | Low | High | Implement proper disposal |
| Performance on large files | Low | Medium | Use streaming mode |

### 7.2 Mitigation Strategies

1. **VLC Detection**: Check for VLC on startup, provide installation wizard
2. **Platform Testing**: CI/CD with tests on Windows, macOS, Linux
3. **Disposal Audit**: Review all IDisposable implementations
4. **Streaming Mode**: Use LibVLC's streaming for network content

---

## 8. Performance Considerations

### 8.1 Current Performance Profile

- **Startup Impact**: LibVLC loads on first play, not app start (~100ms)
- **Memory Usage**: ~50-80MB during playback (acceptable)
- **CPU Usage**: Hardware acceleration reduces CPU load significantly

### 8.2 Optimization Opportunities

1. **Lazy Initialization**: Already implemented - VLC loads on demand
2. **Hardware Acceleration**: Ensure --avcodec-hw=any is set
3. **Buffer Tuning**: Current 2000ms caching is good default

---

## 9. Testing Strategy

### 9.1 Unit Tests

```csharp
// Example test structure
public class VideoPlayerServiceTests
{
    [Fact]
    public void LoadMedia_ValidFile_SetsLoadingState() { }
    
    [Fact]
    public void Play_WithLoadedMedia_SetsPlayingState() { }
    
    [Fact]
    public void Seek_BeyondDuration_ClampsToDuration() { }
    
    [Fact]
    public void Dispose_StopsPlayback_ReleasesResources() { }
}
```

### 9.2 Format Compatibility Tests

Test playback of:
- MP4 (H.264, H.265)
- WebM (VP8, VP9)
- MKV (various codecs)
- AVI (legacy support)
- Audio-only (MP3, M4A)

---

## 10. Next Steps (Immediate Actions)

1. **Add Linux/macOS LibVLC packages** to enable cross-platform builds
2. **Create VLC detection service** to check installation on startup
3. **Write unit tests** for VideoPlayerService
4. **Implement thumbnail preview** on seek slider
5. **Add chapter/SponsorBlock support** for enhanced navigation

---

## Appendix: File Locations

| Component | Path |
|-----------|------|
| Interface | `src/MakeItOffline/Services/IVideoPlayerService.cs` |
| Service | `src/MakeItOffline/Services/VideoPlayerService.cs` |
| ViewModel | `src/MakeItOffline/ViewModels/VideoPlayerViewModel.cs` |
| View (XAML) | `src/MakeItOffline/Views/VideoPlayerView.axaml` |
| View (Code) | `src/MakeItOffline/Views/VideoPlayerView.axaml.cs` |
| Project | `src/MakeItOffline/MakeItOffline.Avalonia.csproj` |
