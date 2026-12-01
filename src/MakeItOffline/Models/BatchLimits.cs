using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// When a batch of downloads stops: after this many videos, this many bytes or this many minutes. A batch is the
/// videos queued together from one operation (Download All, a schedule run, a rule's downloads). 0 is no limit.
/// </summary>
public sealed record BatchLimits(int MaxVideos = 0, long MaxBytes = 0, int MaxMinutes = 0)
{
    private const long Megabyte = 1024L * 1024;

    /// <summary>No limit at all.</summary>
    public static BatchLimits None { get; } = new();

    /// <summary>The units offered for the size limit in Settings.</summary>
    public static IReadOnlyList<string> SizeUnits { get; } = ["MB", "GB"];

    /// <summary>Whether nothing limits the batch.</summary>
    public bool IsOff => MaxVideos <= 0 && MaxBytes <= 0 && MaxMinutes <= 0;

    /// <summary>The limits set in Settings > Download Behavior.</summary>
    public static BatchLimits FromSettings(AppSettings settings) => new(
        Math.Max(0, settings.BatchStopAfterVideos),
        ToBytes(settings.BatchStopAfterSize, settings.BatchStopSizeUnit),
        Math.Max(0, settings.BatchStopAfterMinutes));

    /// <summary>A size in MB or GB, in bytes; 0 or less is 0.</summary>
    public static long ToBytes(int size, string? unit) => size <= 0
        ? 0
        : string.Equals(unit, "GB", StringComparison.OrdinalIgnoreCase) ? size * 1024 * Megabyte : size * Megabyte;

    /// <summary>
    /// These limits with some replaced, e.g. a schedule's own limits over the Settings default. Null keeps the
    /// default; 0 means no limit.
    /// </summary>
    public BatchLimits With(int? videos, int? megabytes, int? minutes) => new(
        videos is int v ? Math.Max(0, v) : MaxVideos,
        megabytes is int mb ? ToBytes(mb, "MB") : MaxBytes,
        minutes is int m ? Math.Max(0, m) : MaxMinutes);

    /// <summary>What the limits are, e.g. "2 videos, 500 MB, 30 minutes", or "no limit".</summary>
    public string Describe()
    {
        var parts = new List<string>();
        if (MaxVideos > 0)
            parts.Add($"{MaxVideos} videos");
        if (MaxBytes > 0)
            parts.Add(FormatSize(MaxBytes));
        if (MaxMinutes > 0)
            parts.Add($"{MaxMinutes} minutes");
        return parts.Count == 0 ? "no limit" : string.Join(", ", parts);
    }

    /// <summary>A size as "500 MB" or "2 GB" (whole GB when it is one).</summary>
    public static string FormatSize(long bytes) => bytes >= 1024 * Megabyte && bytes % (1024 * Megabyte) == 0
        ? $"{bytes / (1024 * Megabyte)} GB"
        : $"{Math.Round(bytes / (double)Megabyte, 1)} MB";
}

/// <summary>Why a batch stopped and what was left out.</summary>
/// <param name="Reason">The limit reached, e.g. "20 videos".</param>
/// <param name="Downloaded">How many of the batch's videos finished.</param>
/// <param name="RemovedUrls">The waiting videos taken off the queue.</param>
public sealed record BatchStop(string Reason, int Downloaded, IReadOnlyList<string> RemovedUrls)
{
    /// <summary>"Stopped after 20 videos (limit); 280 not downloaded".</summary>
    public string Message => $"Stopped after {Reason} (limit); {RemovedUrls.Count} not downloaded";
}

/// <summary>
/// Videos queued together from one operation, stopped as a whole when one of its <see cref="Limits"/> is reached.
/// Downloads already running finish; the waiting ones are taken off the queue.
/// </summary>
public sealed class DownloadBatch
{
    private int _stopping;

    public DownloadBatch(BatchLimits limits, DateTime startedUtc)
    {
        Limits = limits;
        StartedUtc = startedUtc;
    }

    public Guid Id { get; } = Guid.NewGuid();

    public BatchLimits Limits { get; }

    /// <summary>When it was queued, in UTC; the time limit counts from here.</summary>
    public DateTime StartedUtc { get; }

    /// <summary>How many of its videos were put in the queue (repeats of queued videos are not).</summary>
    public int Queued { get; internal set; }

    /// <summary>Why it stopped; null while it runs.</summary>
    public BatchStop? Stop { get; private set; }

    /// <summary>Raised once, when a limit stops it.</summary>
    public event Action<BatchStop>? Stopped;

    /// <summary>Only the first caller may stop the batch.</summary>
    internal bool TryBeginStop() => System.Threading.Interlocked.Exchange(ref _stopping, 1) == 0;

    internal void MarkStopped(BatchStop stop)
    {
        Stop = stop;
        Stopped?.Invoke(stop);
    }
}
