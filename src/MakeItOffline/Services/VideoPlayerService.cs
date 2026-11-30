using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using LibVLCSharp.Shared;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Video player service implementation using LibVLC
/// Provides video playback functionality with hardware acceleration support
/// </summary>
public class VideoPlayerService : IVideoPlayerService
{
    private static readonly object SharedLibVlcLock = new();
    private static LibVLC? _sharedLibVLC;
    private static string? _sharedInitializationError;
    private static bool _sharedInitAttempted;
    private static readonly object WarmUpLock = new();
    private static Task? _warmUp;

    private readonly ILoggerService? _logger;
    private LibVLC? _libVLC;
    private MediaPlayer? _mediaPlayer;
    private Media? _currentMedia;
    private PlayerState _state = PlayerState.Idle;
    private bool _isDisposed;
    private System.Timers.Timer? _positionTimer;
    private double _lastReportedPosition;
    private bool _libVLCAvailable;
    private string? _initializationError;

    /// <summary>
    /// Resolves a stored video file path against the configured download folder when relative.
    /// Returns null when the input path is null or whitespace.
    /// </summary>
    public static string? ResolveVideoFilePath(string? filePath, string? downloadFolder)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return null;

        if (Path.IsPathRooted(filePath))
            return filePath;

        if (!string.IsNullOrWhiteSpace(downloadFolder))
            return Path.Combine(downloadFolder, filePath);

        return filePath;
    }

    public PlayerState State
    {
        get => _state;
        private set
        {
            var oldState = _state;
            _state = value;
            if (oldState != value)
            {
                _logger?.LogDebug("Player state changed: {OldState} -> {NewState}", oldState, value);
                StateChanged?.Invoke(this, new PlayerStateChangedEventArgs
                {
                    OldState = oldState,
                    NewState = value
                });
            }
        }
    }

    public double Position => _mediaPlayer?.Position * Duration ?? 0;

    public double Duration => _mediaPlayer?.Length / 1000.0 ?? 0;

    public double Volume
    {
        get => _mediaPlayer?.Volume / 100.0 ?? 0.5;
        set
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Volume = (int)Math.Clamp(value * 100, 0, 100);
                _logger?.LogDebug("Volume set to {Volume}%", _mediaPlayer.Volume);
            }
        }
    }

    public bool IsMuted
    {
        get => _mediaPlayer?.Mute ?? false;
        set
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Mute = value;
                _logger?.LogDebug("Mute set to {IsMuted}", value);
            }
        }
    }

    public double PlaybackSpeed
    {
        get => _mediaPlayer?.Rate ?? 1.0f;
        set
        {
            if (_mediaPlayer != null)
            {
                var clampedSpeed = (float)Math.Clamp(value, 0.25, 4.0);
                _mediaPlayer.SetRate(clampedSpeed);
                _logger?.LogDebug("Playback speed set to {Speed}x", clampedSpeed);
            }
        }
    }

    public bool IsFullscreen
    {
        get => _mediaPlayer?.Fullscreen ?? false;
        set
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Fullscreen = value;
                _logger?.LogDebug("Fullscreen set to {IsFullscreen}", value);
            }
        }
    }

    public string[] AudioTracks
    {
        get
        {
            if (_mediaPlayer?.AudioTrackDescription == null)
                return Array.Empty<string>();

            return _mediaPlayer.AudioTrackDescription
                .Select(t => t.Name ?? $"Track {t.Id}")
                .ToArray();
        }
    }

    public string[] SubtitleTracks
    {
        get
        {
            if (_mediaPlayer?.SpuDescription == null)
                return Array.Empty<string>();

            return _mediaPlayer.SpuDescription
                .Select(t => t.Name ?? $"Subtitle {t.Id}")
                .ToArray();
        }
    }

    public int SelectedAudioTrack
    {
        get => _mediaPlayer?.AudioTrack ?? -1;
        set
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.SetAudioTrack(value);
                _logger?.LogDebug("Audio track set to {TrackId}", value);
            }
        }
    }

    public int SelectedSubtitleTrack
    {
        get => _mediaPlayer?.Spu ?? -1;
        set
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.SetSpu(value);
                _logger?.LogDebug("Subtitle track set to {TrackId}", value);
            }
        }
    }

    public event EventHandler<PlayerStateChangedEventArgs>? StateChanged;
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;
    public event EventHandler<PlayerErrorEventArgs>? ErrorOccurred;
    public event EventHandler<MediaLoadedEventArgs>? MediaLoaded;
    public event EventHandler? EndReached;

    public VideoPlayerService(ILoggerService? logger = null)
    {
        _logger = logger;
        _logger?.LogInformation("Initializing VideoPlayerService with LibVLC");

        try
        {
            _libVLC = GetOrCreateSharedLibVLC(_logger, out var initError);
            if (_libVLC == null)
            {
                _libVLCAvailable = false;
                _initializationError = initError;
                return;
            }

            _mediaPlayer = new MediaPlayer(_libVLC);

            AttachEventHandlers();
            InitializePositionTimer();

            _libVLCAvailable = true;
            _logger?.LogInformation("VideoPlayerService initialized successfully. LibVLC version: {Version}",
                _libVLC.Version);
        }
        catch (Exception ex)
        {
            _libVLCAvailable = false;
            _initializationError = GetLibVLCInstallInstructions(ex);
            _logger?.LogError(ex, "Failed to initialize VideoPlayerService: {Error}", _initializationError);

            // Don't throw - allow the service to be created but in a non-functional state
            // The UI can check IsLibVLCAvailable and show appropriate messaging
        }
    }

    /// <summary>
    /// Loads LibVLC on a background thread. Without a plugin cache, LibVLC scans its ~300 plugins on first
    /// use, which took 15 s; on the UI thread that froze the window. Await this before creating the player.
    /// Repeated calls share one load.
    /// </summary>
    public static Task WarmUpAsync(ILoggerService? logger)
    {
        lock (WarmUpLock)
        {
            return _warmUp ??= Task.Run(() =>
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                var libVlc = GetOrCreateSharedLibVLC(logger, out _);
                logger?.LogInformation("LibVLC warm-up finished in {Elapsed} ms (available: {Available})",
                    stopwatch.ElapsedMilliseconds, libVlc != null);
            });
        }
    }

    private static LibVLC? GetOrCreateSharedLibVLC(ILoggerService? logger, out string? initError)
    {
        lock (SharedLibVlcLock)
        {
            if (_sharedLibVLC != null)
            {
                initError = null;
                return _sharedLibVLC;
            }

            if (_sharedInitAttempted)
            {
                initError = _sharedInitializationError;
                return null;
            }

            _sharedInitAttempted = true;
            try
            {
                var libvlcDir = GetBundledLibVlcDirectory();
                if (libvlcDir != null)
                {
                    logger?.LogInformation("Initializing LibVLC from bundled directory: {LibVlcDirectory}", libvlcDir);
                    try
                    {
                        Core.Initialize(libvlcDir);
                    }
                    catch (Exception bundledEx)
                    {
                        logger?.LogWarning("Bundled LibVLC initialization from {LibVlcDirectory} failed ({Error}); falling back to default discovery",
                            libvlcDir, bundledEx.Message);
                        Core.Initialize();
                    }
                }
                else
                {
                    logger?.LogInformation("Initializing LibVLC with default library discovery");
                    Core.Initialize();
                }

                var options = new List<string>
                {
                    "--file-caching=2000",
                    "--network-caching=2000",
                    // LibVLC matches subtitle files by name using only Latin letters, so in a folder of Arabic
                    // titles every subtitle "matches" every video. Subtitles are attached explicitly instead.
                    "--no-sub-autodetect-file"
                };

                if (OperatingSystem.IsLinux())
                {
                    options.Insert(0, "--no-xlib");
                }

                _sharedLibVLC = new LibVLC(enableDebugLogs: false, options.ToArray());
                _sharedInitializationError = null;
                initError = null;

                logger?.LogInformation("Shared LibVLC instance initialized. Version: {Version}", _sharedLibVLC.Version);
                return _sharedLibVLC;
            }
            catch (Exception ex)
            {
                _sharedInitializationError = GetLibVLCInstallInstructions(ex);
                initError = _sharedInitializationError;
                logger?.LogError(ex, "Failed to initialize shared LibVLC instance: {Error}", _sharedInitializationError);
                return null;
            }
        }
    }

    private static string? GetBundledLibVlcDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            var rid = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.Arm64 => "win-arm64",
                Architecture.X86 => "win-x86",
                _ => "win-x64"
            };
            return FindBundledLibVlcDirectory(AppContext.BaseDirectory, rid, "libvlc.dll");
        }

        if (OperatingSystem.IsMacOS())
        {
            var rid = RuntimeInformation.ProcessArchitecture == Architecture.Arm64
                ? "osx-arm64"
                : "osx-x64";
            return FindBundledLibVlcDirectory(AppContext.BaseDirectory, rid, "libvlc.dylib");
        }

        return null;
    }

    internal static string? FindBundledLibVlcDirectory(string baseDirectory, string rid, string libraryFileName)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory) || string.IsNullOrWhiteSpace(rid) || string.IsNullOrWhiteSpace(libraryFileName))
            return null;

        var ridRoot = Path.Combine(baseDirectory, "libvlc", rid);
        string[] candidates =
        [
            Path.Combine(ridRoot, "lib"),
            ridRoot
        ];

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, libraryFileName)))
                return candidate;
        }

        return null;
    }

    /// <summary>
    /// Gets whether LibVLC is available and the player is ready to use
    /// </summary>
    public bool IsLibVLCAvailable => _libVLCAvailable;

    /// <summary>
    /// Gets the initialization error message with platform-specific install instructions
    /// </summary>
    public string? GetInitializationError() => _initializationError;

    /// <summary>
    /// Generates platform-specific installation instructions for LibVLC
    /// </summary>
    private static string GetLibVLCInstallInstructions(Exception ex)
    {
        var platform = Environment.OSVersion.Platform;
        var instructions = "LibVLC is not installed or could not be initialized.\n\n";

        if (OperatingSystem.IsWindows())
        {
            instructions += "Windows Installation:\n" +
                           "1. The VideoLAN.LibVLC.Windows package should install automatically via NuGet\n" +
                           "2. If missing, download VLC from: https://www.videolan.org/vlc/\n" +
                           "3. Ensure libvlc.dll and libvlccore.dll are in your application directory\n\n";
        }
        else if (OperatingSystem.IsMacOS())
        {
            instructions += "macOS Installation:\n" +
                           "1. Install via Homebrew: brew install --cask vlc\n" +
                           "2. Or download from: https://www.videolan.org/vlc/\n" +
                           "3. The VideoLAN.LibVLC.Mac package provides the necessary libraries\n\n";
        }
        else if (OperatingSystem.IsLinux())
        {
            instructions += "Linux Installation:\n" +
                           "Ubuntu/Debian: sudo apt-get install vlc libvlc-dev\n" +
                           "Fedora/RHEL: sudo dnf install vlc vlc-devel\n" +
                           "Arch: sudo pacman -S vlc\n\n";
        }

        instructions += $"Technical Details:\n{ex.Message}";
        return instructions;
    }

    private void AttachEventHandlers()
    {
        if (_mediaPlayer == null) return;

        _mediaPlayer.Playing += (sender, e) =>
        {
            _logger?.LogDebug("MediaPlayer event: Playing");
            State = PlayerState.Playing;
            _positionTimer?.Start();
        };

        _mediaPlayer.Paused += (sender, e) =>
        {
            _logger?.LogDebug("MediaPlayer event: Paused");
            State = PlayerState.Paused;
            _positionTimer?.Stop();
        };

        _mediaPlayer.Stopped += (sender, e) =>
        {
            _logger?.LogDebug("MediaPlayer event: Stopped");
            State = PlayerState.Stopped;
            _positionTimer?.Stop();
        };

        _mediaPlayer.EndReached += (sender, e) =>
        {
            _logger?.LogDebug("MediaPlayer event: EndReached");
            State = PlayerState.Stopped;
            _positionTimer?.Stop();
            EndReached?.Invoke(this, EventArgs.Empty);
        };

        _mediaPlayer.EncounteredError += (sender, e) =>
        {
            _logger?.LogError("MediaPlayer encountered an error");
            State = PlayerState.Error;
            _positionTimer?.Stop();
            ErrorOccurred?.Invoke(this, new PlayerErrorEventArgs
            {
                Message = "An error occurred during playback"
            });
        };

        _mediaPlayer.LengthChanged += (sender, e) =>
        {
            _logger?.LogDebug("MediaPlayer event: LengthChanged - {Length}ms", e.Length);
            OnMediaLoaded();
        };
    }

    private void InitializePositionTimer()
    {
        _positionTimer = new System.Timers.Timer(500);
        _positionTimer.Elapsed += (sender, e) =>
        {
            if (_mediaPlayer == null || State != PlayerState.Playing)
                return;

            var currentPosition = Position;
            if (Math.Abs(currentPosition - _lastReportedPosition) >= 0.5)
            {
                _lastReportedPosition = currentPosition;
                PositionChanged?.Invoke(this, new PositionChangedEventArgs
                {
                    PositionSeconds = currentPosition,
                    DurationSeconds = Duration,
                    PercentComplete = Duration > 0 ? (currentPosition / Duration) * 100 : 0
                });
            }
        };
    }

    public void LoadMedia(string filePath)
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(VideoPlayerService));

        if (!_libVLCAvailable || _libVLC == null)
        {
            var error = "Cannot load media - LibVLC is not available. " + (_initializationError ?? "");
            _logger?.LogError(error);
            throw new InvalidOperationException(error);
        }

        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentNullException(nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Video file not found: {filePath}", filePath);

        var fullPath = Path.GetFullPath(filePath);
        _logger?.LogInformation("Loading media: {FilePath}", fullPath);

        try
        {
            State = PlayerState.Loading;

            _currentMedia?.Dispose();
            _currentMedia = new Media(_libVLC, fullPath, FromType.FromPath);
            foreach (var subtitle in FindSubtitleFiles(fullPath))
            {
                _currentMedia.AddSlave(MediaSlaveType.Subtitle, 4, new Uri(subtitle).AbsoluteUri);
                _logger?.LogDebug("Attached subtitle {Subtitle}", Path.GetFileName(subtitle));
            }

            if (_mediaPlayer != null)
            {
                _mediaPlayer.Media = _currentMedia;
                _logger?.LogInformation("Media loaded successfully: {FilePath}", fullPath);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load media: {FilePath}", filePath);
            State = PlayerState.Error;
            ErrorOccurred?.Invoke(this, new PlayerErrorEventArgs
            {
                Message = $"Failed to load media: {Path.GetFileName(filePath)}",
                Exception = ex
            });
            throw;
        }
    }

    private static readonly string[] SubtitleExtensions = [".srt", ".vtt", ".ass", ".ssa", ".sub"];

    /// <summary>
    /// Subtitle files that belong to this video: "Title.srt" or "Title.lang.vtt" next to it (yt-dlp and
    /// Tartube naming). Only an exact title match counts, so other videos' subtitles are never attached.
    /// When both .srt and .vtt exist for a language, one is enough.
    /// </summary>
    internal static IReadOnlyList<string> FindSubtitleFiles(string videoPath)
    {
        var folder = Path.GetDirectoryName(videoPath);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            return [];
        var stem = Path.GetFileNameWithoutExtension(videoPath);
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(folder, stem + ".*"))
        {
            var extension = Path.GetExtension(file);
            if (!SubtitleExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                continue;
            var middle = Path.GetFileNameWithoutExtension(file);
            if (!middle.Equals(stem, StringComparison.Ordinal) && !middle.StartsWith(stem + ".", StringComparison.Ordinal))
                continue;
            var language = middle.Length > stem.Length ? middle[(stem.Length + 1)..] : string.Empty;
            // A language tag is short ("ar", "en-US", "ar-orig"); a longer remainder is another video's title
            if (language.Length > 12 || language.Contains(' '))
                continue;
            if (!found.TryGetValue(language, out var existing) ||
                Array.IndexOf(SubtitleExtensions, extension.ToLowerInvariant()) < Array.IndexOf(SubtitleExtensions, Path.GetExtension(existing).ToLowerInvariant()))
            {
                found[language] = file;
            }
        }
        return found.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).Select(pair => pair.Value).ToList();
    }

    public void Play()
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(VideoPlayerService));

        if (!_libVLCAvailable)
        {
            _logger?.LogWarning("Cannot play - LibVLC is not available");
            return;
        }

        if (_mediaPlayer?.Media == null)
        {
            _logger?.LogWarning("Cannot play - no media loaded");
            return;
        }

        _logger?.LogDebug("Starting playback");
        _mediaPlayer.Play();
    }

    public void Pause()
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(VideoPlayerService));

        if (_mediaPlayer == null)
            return;

        _logger?.LogDebug("Pausing playback");
        _mediaPlayer.Pause();
    }

    public void Stop()
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(VideoPlayerService));

        if (_mediaPlayer == null)
            return;

        _logger?.LogDebug("Stopping playback");
        _mediaPlayer.Stop();
    }

    public void Seek(double positionSeconds)
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(VideoPlayerService));

        if (_mediaPlayer == null || Duration <= 0)
            return;

        var clampedPosition = Math.Clamp(positionSeconds, 0, Duration);
        var position = (float)(clampedPosition / Duration);

        _logger?.LogDebug("Seeking to {Position:F2}s ({Percent:F1}%)", clampedPosition, position * 100);
        _mediaPlayer.Position = position;
    }

    public void SeekRelative(double deltaSeconds)
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(VideoPlayerService));

        var newPosition = Position + deltaSeconds;
        Seek(newPosition);
    }

    public void TogglePlayPause()
    {
        if (State == PlayerState.Playing)
            Pause();
        else
            Play();
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
    }

    public void ToggleFullscreen()
    {
        IsFullscreen = !IsFullscreen;
    }

    public object? GetNativePlayer()
    {
        return _mediaPlayer;
    }

    private void OnMediaLoaded()
    {
        if (_mediaPlayer == null)
            return;

        var duration = Duration;
        if (duration <= 0)
            return;

        _logger?.LogInformation("Media metadata loaded - Duration: {Duration:F2}s", duration);

        MediaLoaded?.Invoke(this, new MediaLoadedEventArgs
        {
            DurationSeconds = duration,
            Width = 0,
            Height = 0,
            Title = _currentMedia?.Meta(MetadataType.Title)
        });
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _logger?.LogInformation("Disposing VideoPlayerService");

        _positionTimer?.Stop();
        _positionTimer?.Dispose();
        _positionTimer = null;

        _mediaPlayer?.Stop();
        _currentMedia?.Dispose();
        _mediaPlayer?.Dispose();
        // Do NOT dispose _libVLC: it is a shared process-wide instance reused across player windows.

        _currentMedia = null;
        _mediaPlayer = null;
        _libVLC = null;

        _isDisposed = true;
        _logger?.LogInformation("VideoPlayerService disposed");
    }
}
