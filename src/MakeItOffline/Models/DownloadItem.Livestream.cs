using System;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// A download that records a livestream: it has no size or end to show a percentage of, only how long it has
/// recorded and how much.
/// </summary>
public partial class DownloadItem
{
    /// <summary>Records a livestream instead of downloading a finished video.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecordingText))]
    [NotifyPropertyChangedFor(nameof(CanStopRecording))]
    private bool _isLiveRecording;

    /// <summary>The stream has not started; yt-dlp waits for it (<c>--wait-for-video</c>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecordingText))]
    private bool _isWaitingForStream;

    /// <summary>When the stream is scheduled to start (UTC), for a recording that waits.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecordingText))]
    private DateTime? _liveStartsAt;

    /// <summary>How much of the stream has been recorded.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecordingText))]
    private TimeSpan _recordedDuration;

    /// <summary>Stop recording was pressed: the recording ends and what was recorded is kept.</summary>
    public bool StopRecordingRequested { get; set; }

    /// <summary>Whether Stop recording can be pressed.</summary>
    public bool CanStopRecording => IsLiveRecording && Status == DownloadStatus.Downloading;

    /// <summary>"● Recording 00:42:10 · 1.2 GB", or "Waiting for stream (starts 18:00)"; null for other downloads.</summary>
    public string? RecordingText
    {
        get
        {
            if (!IsLiveRecording)
                return null;
            if (IsWaitingForStream && RecordedDuration == TimeSpan.Zero && DownloadedBytes == 0)
            {
                return LiveStartsAt is { } start
                    ? $"Waiting for stream (starts {DateTime.SpecifyKind(start, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)})"
                    : "Waiting for stream";
            }

            var duration = $"{(int)RecordedDuration.TotalHours:00}:{RecordedDuration.Minutes:00}:{RecordedDuration.Seconds:00}";
            return Status == DownloadStatus.Downloading
                ? $"● Recording {duration} · {FormatBytes(DownloadedBytes)}"
                : $"Recorded {duration} · {FormatBytes(DownloadedBytes)}";
        }
    }

    /// <summary>The recording line and Stop recording follow the status and the bytes recorded.</summary>
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (IsLiveRecording && e.PropertyName is nameof(Status) or nameof(DownloadedBytes))
        {
            base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(RecordingText)));
            base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(CanStopRecording)));
        }
    }
}
