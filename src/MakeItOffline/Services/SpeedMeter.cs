using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Measures how fast a download receives data over the last few seconds.
/// </summary>
/// <remarks>
/// yt-dlp reports the average speed since the file started, which stays high long after a fast start and
/// is not the current rate, so the speeds of several downloads do not add up to what the connection carries.
/// The meter counts what actually arrived instead. Thread-safe: progress and the refresh timer report from different threads.
/// </remarks>
public sealed class SpeedMeter
{
    private readonly TimeSpan _window;
    private readonly Queue<(DateTime At, double Received)> _samples = new();
    private readonly object _lock = new();
    private double _received;
    private double? _lastFraction;

    public SpeedMeter(TimeSpan? window = null) => _window = window ?? TimeSpan.FromSeconds(3);

    /// <summary>Records the progress of the file being downloaded (0 to 1) and its size, as yt-dlp reports them.</summary>
    public void Report(double fraction, long fileSize, DateTime now)
    {
        lock (_lock)
        {
            // Progress going back means the next file (the audio after the video) started from 0
            if (_lastFraction is { } last && fraction >= last)
            {
                // Counted from the change of progress, so a refined size estimate does not count as data
                _received += (fraction - last) * fileSize;
            }

            _lastFraction = fraction;
            _samples.Enqueue((now, _received));
            Trim(now);
        }
    }

    /// <summary>The bytes per second received in the last few seconds; 0 when nothing arrives.</summary>
    public double BytesPerSecond(DateTime now)
    {
        lock (_lock)
        {
            Trim(now);
            if (_samples.Count < 2)
            {
                return 0;
            }

            var (since, receivedThen) = _samples.Peek();
            var seconds = (now - since).TotalSeconds;
            return seconds <= 0 ? 0 : (_received - receivedThen) / seconds;
        }
    }

    /// <summary>How long the rest of the file takes at <paramref name="bytesPerSecond"/>; null when it is not moving.</summary>
    public static TimeSpan? Remaining(double fraction, long fileSize, double bytesPerSecond) =>
        bytesPerSecond <= 0 || fileSize <= 0
            ? null
            : TimeSpan.FromSeconds(Math.Round(Math.Max(0, 1 - fraction) * fileSize / bytesPerSecond));

    /// <summary>Keeps one sample from before the window as the starting point of the measurement.</summary>
    private void Trim(DateTime now)
    {
        var start = now - _window;
        while (_samples.Count > 1 && SecondOldest() <= start)
        {
            _samples.Dequeue();
        }

        // A lone sample older than the window means nothing arrived since: no speed
        if (_samples.Count == 1 && _samples.Peek().At < start)
        {
            _samples.Clear();
        }
    }

    private DateTime SecondOldest()
    {
        using var e = _samples.GetEnumerator();
        e.MoveNext();
        e.MoveNext();
        return e.Current.At;
    }
}
