using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Represents a single download item in the queue
/// </summary>
public partial class DownloadItem : ObservableObject
{
    [ObservableProperty]
    private string _id = Guid.NewGuid().ToString();

    [ObservableProperty]
    private string _url = string.Empty;

    [ObservableProperty]
    private string _title = "Loading...";

    [ObservableProperty]
    private string _thumbnailUrl = string.Empty;

    [ObservableProperty]
    private DownloadStatus _status = DownloadStatus.Queued;

    [ObservableProperty]
    private double _progress = 0.0;

    [ObservableProperty]
    private string _progressInfo = "Queued";

    [ObservableProperty]
    private long _downloadedBytes = 0;

    [ObservableProperty]
    private long _totalBytes = 0;

    [ObservableProperty]
    private double _downloadSpeed = 0.0;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private DateTime _addedDate = DateTime.Now;

    [ObservableProperty]
    private DateTime? _completedDate;

    /// <summary>
    /// Formatted progress text (e.g., "70% - 150 MB / 215 MB")
    /// </summary>
    public string ProgressText =>
        Status switch
        {
            DownloadStatus.Downloading => $"{Progress:F1}% - {FormatBytes(DownloadedBytes)} / {FormatBytes(TotalBytes)} - {FormatBytes((long)DownloadSpeed)}/s",
            DownloadStatus.Complete => $"Complete - {FormatBytes(TotalBytes)}",
            DownloadStatus.Failed => $"Failed: {ErrorMessage}",
            DownloadStatus.Cancelled => "Cancelled",
            _ => ProgressInfo
        };

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}

/// <summary>
/// Download status enum
/// </summary>
public enum DownloadStatus
{
    Queued,
    Downloading,
    Complete,
    Failed,
    Cancelled,
    Paused
}
