using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for downloading videos using yt-dlp
/// </summary>
public class DownloadService
{
    private readonly YoutubeDL _ytdl;
    private readonly SemaphoreSlim _throttle;
    private readonly string _downloadFolder;

    public DownloadService(AppSettings settings)
    {
        _downloadFolder = settings.DownloadFolder;
        _ytdl = new YoutubeDL();

        // Configure yt-dlp path from settings
        _ytdl.YoutubeDLPath = settings.YtDlpPath;
        _ytdl.FFmpegPath = settings.FFmpegPath;
        _ytdl.OutputFolder = _downloadFolder;
        _ytdl.OutputFileTemplate = "%(title)s.%(ext)s";

        _throttle = new SemaphoreSlim(settings.MaxConcurrentDownloads);

        // Ensure download folder exists
        Directory.CreateDirectory(_downloadFolder);
    }

    /// <summary>
    /// Fetch video metadata without downloading
    /// </summary>
    public async Task<VideoData?> FetchVideoInfoAsync(
        DownloadItem item,
        CancellationToken cancellationToken = default)
    {
        try
        {
            item.Status = DownloadStatus.Queued;
            item.ProgressInfo = "Fetching video info...";

            var result = await _ytdl.RunVideoDataFetch(item.Url, ct: cancellationToken);

            if (result.Success && result.Data != null)
            {
                // Update item with video info
                item.Title = result.Data.Title ?? "Unknown Title";
                item.ThumbnailUrl = result.Data.Thumbnail ?? "";

                return result.Data;
            }
            else
            {
                item.Status = DownloadStatus.Failed;
                item.ErrorMessage = "Failed to fetch video info";
                return null;
            }
        }
        catch (Exception ex)
        {
            item.Status = DownloadStatus.Failed;
            item.ErrorMessage = ex.Message;
            return null;
        }
    }

    /// <summary>
    /// Download a video with progress tracking
    /// </summary>
    public async Task<bool> DownloadVideoAsync(
        DownloadItem item,
        CancellationToken cancellationToken = default)
    {
        await _throttle.WaitAsync(cancellationToken);

        try
        {
            item.Status = DownloadStatus.Downloading;
            item.ProgressInfo = "Starting download...";

            var progressReporter = new Progress<DownloadProgress>(p =>
            {
                // Update download item with progress
                // Parse progress percentage (it's a float between 0 and 1)
                if (p.Progress > 0)
                {
                    item.Progress = p.Progress * 100;
                    item.ProgressInfo = $"Downloading... {item.Progress:F1}%";
                }

                // Note: YoutubeDLSharp DownloadProgress properties are mostly strings
                // For now, we'll just update progress percentage
                // Full progress details can be added later with proper parsing
            });

            var options = new OptionSet
            {
                Format = "best",
                Output = Path.Combine(_downloadFolder, "%(title)s.%(ext)s")
            };

            var result = await _ytdl.RunVideoDownload(
                item.Url,
                progress: progressReporter,
                ct: cancellationToken,
                overrideOptions: options);

            if (result.Success)
            {
                item.Status = DownloadStatus.Complete;
                item.Progress = 100;
                item.CompletedDate = DateTime.Now;
                item.ProgressInfo = "Complete";
                return true;
            }
            else
            {
                item.Status = DownloadStatus.Failed;
                item.ErrorMessage = result.ErrorOutput?.Length > 0
                    ? string.Join("\n", result.ErrorOutput)
                    : "Download failed";
                return false;
            }
        }
        catch (OperationCanceledException)
        {
            item.Status = DownloadStatus.Cancelled;
            item.ProgressInfo = "Cancelled";
            return false;
        }
        catch (Exception ex)
        {
            item.Status = DownloadStatus.Failed;
            item.ErrorMessage = ex.Message;
            item.ProgressInfo = "Failed";
            return false;
        }
        finally
        {
            _throttle.Release();
        }
    }

    /// <summary>
    /// Check if yt-dlp is available
    /// </summary>
    public async Task<bool> CheckYtDlpAvailableAsync()
    {
        try
        {
            // Just try to fetch version, don't update
            var result = await _ytdl.RunVideoDataFetch("https://www.youtube.com/watch?v=dQw4w9WgXcQ");
            return result != null;
        }
        catch
        {
            return false;
        }
    }
}
