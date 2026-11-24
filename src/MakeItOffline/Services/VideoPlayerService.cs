using System;
using System.IO;
using System.Linq;
using LibVLCSharp.Shared;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Video player service implementation using LibVLC
/// Provides video playback functionality with hardware acceleration support
/// </summary>
public class VideoPlayerService : IVideoPlayerService
{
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
            Core.Initialize();
            _libVLC = new LibVLC(enableDebugLogs: false, new[]
            {
                "--no-xlib",
                "--file-caching=2000",
                "--network-caching=2000"
            });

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

        if (!_libVLCAvailable)
        {
            var error = "Cannot load media - LibVLC is not available. " + (_initializationError ?? "");
            _logger?.LogError(error);
            throw new InvalidOperationException(error);
        }

        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentNullException(nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Video file not found: {filePath}", filePath);

        _logger?.LogInformation("Loading media: {FilePath}", filePath);

        try
        {
            State = PlayerState.Loading;

            _currentMedia?.Dispose();
            _currentMedia = new Media(_libVLC, new Uri(filePath));

            if (_mediaPlayer != null)
            {
                _mediaPlayer.Media = _currentMedia;
                _logger?.LogInformation("Media loaded successfully: {FilePath}", filePath);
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
        _libVLC?.Dispose();

        _currentMedia = null;
        _mediaPlayer = null;
        _libVLC = null;

        _isDisposed = true;
        _logger?.LogInformation("VideoPlayerService disposed");
    }
}
