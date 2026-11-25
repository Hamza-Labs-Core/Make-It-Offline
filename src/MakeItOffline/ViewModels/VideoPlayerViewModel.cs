using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// ViewModel for video player with watch history tracking
/// </summary>
public partial class VideoPlayerViewModel : ViewModelBase, IDisposable
{
    private readonly IVideoPlayerService _playerService;
    private readonly IWatchHistoryRepository _watchHistoryRepository;
    private readonly ILogger<VideoPlayerViewModel> _logger;
    private Timer? _watchHistoryUpdateTimer;
    private Video? _currentVideo;
    private bool _isDisposed;

    [ObservableProperty]
    private PlayerState _playerState = PlayerState.Idle;

    [ObservableProperty]
    private double _position;

    [ObservableProperty]
    private double _duration;

    [ObservableProperty]
    private double _percentComplete;

    [ObservableProperty]
    private double _volume = 0.5;

    [ObservableProperty]
    private bool _isMuted;

    [ObservableProperty]
    private double _playbackSpeed = 1.0;

    [ObservableProperty]
    private bool _isFullscreen;

    [ObservableProperty]
    private string _videoTitle = "No video loaded";

    [ObservableProperty]
    private string _positionText = "00:00";

    [ObservableProperty]
    private string _durationText = "00:00";

    [ObservableProperty]
    private bool _showControls = true;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private List<string> _availableAudioTracks = new();

    [ObservableProperty]
    private List<string> _availableSubtitleTracks = new();

    [ObservableProperty]
    private int _selectedAudioTrack = -1;

    [ObservableProperty]
    private int _selectedSubtitleTrack = -1;

    public bool IsPlaying => PlayerState == PlayerState.Playing;
    public bool IsPaused => PlayerState == PlayerState.Paused;
    public bool IsLoading => PlayerState == PlayerState.Loading;

    public IVideoPlayerService PlayerService => _playerService;

    public VideoPlayerViewModel(
        IVideoPlayerService playerService,
        IWatchHistoryRepository watchHistoryRepository,
        ILogger<VideoPlayerViewModel> logger)
    {
        _playerService = playerService;
        _watchHistoryRepository = watchHistoryRepository;
        _logger = logger;

        AttachPlayerEvents();
        InitializeWatchHistoryTimer();
    }

    private void AttachPlayerEvents()
    {
        _playerService.StateChanged += OnPlayerStateChanged;
        _playerService.PositionChanged += OnPositionChanged;
        _playerService.ErrorOccurred += OnErrorOccurred;
        _playerService.MediaLoaded += OnMediaLoaded;
        _playerService.EndReached += OnEndReached;
    }

    private void InitializeWatchHistoryTimer()
    {
        _watchHistoryUpdateTimer = new Timer(5000);
        _watchHistoryUpdateTimer.Elapsed += async (s, e) => await UpdateWatchHistoryAsync();
    }

    public async Task LoadVideoAsync(Video video)
    {
        if (video.FilePath == null || !System.IO.File.Exists(video.FilePath))
        {
            _logger.LogError("Cannot load video: file path is null or file does not exist - {FilePath}", video.FilePath);
            HasError = true;
            ErrorMessage = "Video file not found. The file may have been moved or deleted.";
            return;
        }

        try
        {
            _logger.LogInformation("Loading video: {Title} ({FilePath})", video.Title, video.FilePath);

            _currentVideo = video;
            VideoTitle = video.Title;
            HasError = false;
            ErrorMessage = string.Empty;

            _playerService.LoadMedia(video.FilePath);

            var watchHistory = await _watchHistoryRepository.GetByVideoIdAsync(video.Id);
            if (watchHistory != null && watchHistory.LastPositionSeconds > 0)
            {
                _logger.LogInformation("Restoring playback position: {Position:F2}s", watchHistory.LastPositionSeconds);
                await Task.Delay(500);
                _playerService.Seek(watchHistory.LastPositionSeconds);
            }

            _watchHistoryUpdateTimer?.Start();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load video: {Title}", video.Title);
            HasError = true;
            ErrorMessage = $"Failed to load video: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Play()
    {
        _logger.LogDebug("Play command");
        _playerService.Play();
    }

    [RelayCommand]
    private void Pause()
    {
        _logger.LogDebug("Pause command");
        _playerService.Pause();
    }

    [RelayCommand]
    private void Stop()
    {
        _logger.LogDebug("Stop command");
        _playerService.Stop();
        _watchHistoryUpdateTimer?.Stop();
    }

    [RelayCommand]
    private void TogglePlayPause()
    {
        _logger.LogDebug("TogglePlayPause command");
        _playerService.TogglePlayPause();
    }

    [RelayCommand]
    private void ToggleMute()
    {
        _playerService.ToggleMute();
    }

    [RelayCommand]
    private void ToggleFullscreen()
    {
        _playerService.ToggleFullscreen();
    }

    [RelayCommand]
    private void SeekForward10()
    {
        _logger.LogDebug("Seek forward 10 seconds");
        _playerService.SeekRelative(10);
    }

    [RelayCommand]
    private void SeekBackward10()
    {
        _logger.LogDebug("Seek backward 10 seconds");
        _playerService.SeekRelative(-10);
    }

    [RelayCommand]
    private void SeekToPosition(double position)
    {
        _logger.LogDebug("Seek to position: {Position:F2}", position);
        _playerService.Seek(position);
    }

    // Speeds offered by the player buttons
    public const double Speed0_5 = 0.5;
    public const double Speed0_75 = 0.75;
    public const double Speed1_0 = 1.0;
    public const double Speed1_25 = 1.25;
    public const double Speed1_5 = 1.5;
    public const double Speed2_0 = 2.0;

    [RelayCommand]
    private void SetSpeed(double speed)
    {
        _logger.LogDebug("Set playback speed: {Speed}x", speed);
        PlaybackSpeed = speed;
        _playerService.PlaybackSpeed = speed;
    }

    [RelayCommand]
    private async Task MarkAsWatchedAsync()
    {
        if (_currentVideo == null) return;

        _logger.LogInformation("Marking video as watched: {Title}", _currentVideo.Title);
        await _watchHistoryRepository.SetWatchedAsync(_currentVideo.Id, true);
    }

    [RelayCommand]
    private async Task MarkAsUnwatchedAsync()
    {
        if (_currentVideo == null) return;

        _logger.LogInformation("Marking video as unwatched: {Title}", _currentVideo.Title);
        await _watchHistoryRepository.SetWatchedAsync(_currentVideo.Id, false);
    }

    partial void OnVolumeChanged(double value)
    {
        _playerService.Volume = value;
    }

    partial void OnSelectedAudioTrackChanged(int value)
    {
        _playerService.SelectedAudioTrack = value;
    }

    partial void OnSelectedSubtitleTrackChanged(int value)
    {
        _playerService.SelectedSubtitleTrack = value;
    }

    private void OnPlayerStateChanged(object? sender, PlayerStateChangedEventArgs e)
    {
        PlayerState = e.NewState;
        OnPropertyChanged(nameof(IsPlaying));
        OnPropertyChanged(nameof(IsPaused));
        OnPropertyChanged(nameof(IsLoading));
    }

    private void OnPositionChanged(object? sender, PositionChangedEventArgs e)
    {
        Position = e.PositionSeconds;
        Duration = e.DurationSeconds;
        PercentComplete = e.PercentComplete;

        PositionText = FormatTime(Position);
        DurationText = FormatTime(Duration);
    }

    private void OnErrorOccurred(object? sender, PlayerErrorEventArgs e)
    {
        _logger.LogError(e.Exception, "Player error: {Message}", e.Message);
        HasError = true;
        ErrorMessage = e.Message;
    }

    private void OnMediaLoaded(object? sender, MediaLoadedEventArgs e)
    {
        _logger.LogInformation("Media loaded - Duration: {Duration:F2}s", e.DurationSeconds);

        Duration = e.DurationSeconds;
        DurationText = FormatTime(Duration);

        AvailableAudioTracks = _playerService.AudioTracks.ToList();
        AvailableSubtitleTracks = _playerService.SubtitleTracks.ToList();
    }

    private async void OnEndReached(object? sender, EventArgs e)
    {
        _logger.LogInformation("Playback ended for video: {Title}", _currentVideo?.Title);

        if (_currentVideo != null)
        {
            await _watchHistoryRepository.SetWatchedAsync(_currentVideo.Id, true);
        }

        _watchHistoryUpdateTimer?.Stop();
    }

    private async Task UpdateWatchHistoryAsync()
    {
        if (_currentVideo == null || PlayerState != PlayerState.Playing)
            return;

        try
        {
            await _watchHistoryRepository.UpdatePositionAsync(
                _currentVideo.Id,
                Position,
                Duration,
                PlaybackSpeed);

            _logger.LogTrace("Watch history updated for video {VideoId}: {Position:F2}s / {Duration:F2}s ({Percent:F1}%)",
                _currentVideo.Id, Position, Duration, PercentComplete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update watch history for video {VideoId}", _currentVideo.Id);
        }
    }

    private static string FormatTime(double seconds)
    {
        var timeSpan = TimeSpan.FromSeconds(seconds);
        return timeSpan.Hours > 0
            ? $"{(int)timeSpan.TotalHours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}"
            : $"{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _logger.LogDebug("Disposing VideoPlayerViewModel");

        _watchHistoryUpdateTimer?.Stop();
        _watchHistoryUpdateTimer?.Dispose();

        _playerService.StateChanged -= OnPlayerStateChanged;
        _playerService.PositionChanged -= OnPositionChanged;
        _playerService.ErrorOccurred -= OnErrorOccurred;
        _playerService.MediaLoaded -= OnMediaLoaded;
        _playerService.EndReached -= OnEndReached;

        _isDisposed = true;
    }
}
