using System;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Track download attempts and retries
/// </summary>
public class DownloadHistory
{
    public int Id { get; set; }
    public int VideoId { get; set; }
    public required Video Video { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DownloadStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public long? BytesDownloaded { get; set; }
    public double? AverageSpeed { get; set; }
}
