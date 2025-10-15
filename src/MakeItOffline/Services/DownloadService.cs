using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for downloading videos using yt-dlp with database persistence
/// </summary>
public class DownloadService
{
    private readonly YoutubeDL _ytdl;
    private readonly SemaphoreSlim _throttle;
    private readonly string _downloadFolder;
    private readonly IVideoRepository _videoRepository;

    public DownloadService(AppSettings settings, IVideoRepository videoRepository)
    {
        _downloadFolder = settings.DownloadFolder;
        _videoRepository = videoRepository;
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
            item.Status = Models.DownloadStatus.Queued;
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
                item.Status = Models.DownloadStatus.Failed;
                item.ErrorMessage = "Failed to fetch video info";
                return null;
            }
        }
        catch (Exception ex)
        {
            item.Status = Models.DownloadStatus.Failed;
            item.ErrorMessage = ex.Message;
            return null;
        }
    }

    /// <summary>
    /// Download a video with progress tracking and database persistence
    /// </summary>
    public async Task<bool> DownloadVideoAsync(
        DownloadItem item,
        CancellationToken cancellationToken = default)
    {
        return await DownloadVideoAsync(item, null, cancellationToken);
    }

    /// <summary>
    /// Download a video with progress tracking, database persistence, and optional profile
    /// </summary>
    public async Task<bool> DownloadVideoAsync(
        DownloadItem item,
        DownloadProfile? profile,
        CancellationToken cancellationToken = default)
    {
        await _throttle.WaitAsync(cancellationToken);

        Video? videoEntity = null;

        try
        {
            // Check if video already exists in database
            videoEntity = await _videoRepository.GetByUrlAsync(item.Url);

            if (videoEntity == null)
            {
                // Create new video entity
                videoEntity = new Video
                {
                    Url = item.Url,
                    Title = item.Title ?? "Unknown Title",
                    ThumbnailUrl = item.ThumbnailUrl,
                    Status = Models.Data.DownloadStatus.Downloading,
                    DownloadProfileId = profile?.Id,
                    CreatedAt = DateTime.UtcNow
                };
                videoEntity = await _videoRepository.AddAsync(videoEntity);
            }
            else
            {
                // Update existing video status
                videoEntity.Status = Models.Data.DownloadStatus.Downloading;
                if (profile != null)
                {
                    videoEntity.DownloadProfileId = profile.Id;
                }
                videoEntity = await _videoRepository.UpdateAsync(videoEntity);
            }

            item.Status = Models.DownloadStatus.Downloading;
            item.ProgressInfo = "Starting download...";

            var progressReporter = new Progress<DownloadProgress>(p =>
            {
                // Update download item with progress
                if (p.Progress > 0)
                {
                    item.Progress = p.Progress * 100;
                    item.ProgressInfo = $"Downloading... {item.Progress:F1}%";
                }
            });

            // Build options from profile or use defaults
            var options = BuildOptionsFromProfile(profile);

            // Fetch video metadata before download
            var metadataResult = await _ytdl.RunVideoDataFetch(item.Url, ct: cancellationToken);
            VideoData? videoData = metadataResult?.Data;

            var result = await _ytdl.RunVideoDownload(
                item.Url,
                progress: progressReporter,
                ct: cancellationToken,
                overrideOptions: options);

            if (result.Success && result.Data != null)
            {
                // result.Data is the file path for RunVideoDownload
                var outputPath = result.Data;
                var fileInfo = new FileInfo(outputPath);

                videoEntity.FilePath = outputPath;
                videoEntity.FileSizeBytes = fileInfo.Exists ? fileInfo.Length : null;

                // Use metadata if available
                if (videoData != null)
                {
                    videoEntity.Title = videoData.Title ?? videoEntity.Title;
                    videoEntity.Format = videoData.Extension;
                    videoEntity.Quality = videoData.Format;
                    videoEntity.Duration = videoData.Duration.HasValue
                        ? TimeSpan.FromSeconds(videoData.Duration.Value)
                        : null;
                    videoEntity.Uploader = videoData.Uploader;
                    videoEntity.UploadDate = videoData.UploadDate;
                    videoEntity.ViewCount = videoData.ViewCount;
                    videoEntity.LikeCount = videoData.LikeCount;
                    videoEntity.Description = videoData.Description;
                }

                videoEntity.Status = Models.Data.DownloadStatus.Complete;
                videoEntity.DownloadedAt = DateTime.UtcNow;

                await _videoRepository.UpdateAsync(videoEntity);

                item.Status = Models.DownloadStatus.Complete;
                item.Progress = 100;
                item.CompletedDate = DateTime.Now;
                item.ProgressInfo = "Complete";
                return true;
            }
            else
            {
                // Update video entity with failure
                var errorMessage = result.ErrorOutput?.Length > 0
                    ? string.Join("\n", result.ErrorOutput)
                    : "Download failed";

                videoEntity.Status = Models.Data.DownloadStatus.Failed;
                videoEntity.ErrorMessage = errorMessage;
                await _videoRepository.UpdateAsync(videoEntity);

                item.Status = Models.DownloadStatus.Failed;
                item.ErrorMessage = errorMessage;
                return false;
            }
        }
        catch (OperationCanceledException)
        {
            // Update video entity with cancelled status
            if (videoEntity != null)
            {
                videoEntity.Status = Models.Data.DownloadStatus.Cancelled;
                await _videoRepository.UpdateAsync(videoEntity);
            }

            item.Status = Models.DownloadStatus.Cancelled;
            item.ProgressInfo = "Cancelled";
            return false;
        }
        catch (Exception ex)
        {
            // Update video entity with failure
            if (videoEntity != null)
            {
                videoEntity.Status = Models.Data.DownloadStatus.Failed;
                videoEntity.ErrorMessage = ex.Message;
                await _videoRepository.UpdateAsync(videoEntity);
            }

            item.Status = Models.DownloadStatus.Failed;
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
    /// Build yt-dlp options from a download profile
    /// </summary>
    private OptionSet BuildOptionsFromProfile(DownloadProfile? profile)
    {
        var options = new OptionSet
        {
            Output = Path.Combine(_downloadFolder, "%(title)s.%(ext)s")
        };

        if (profile == null)
        {
            // Default options
            options.Format = "best";
            return options;
        }

        // Apply profile settings
        if (profile.AudioOnly)
        {
            options.ExtractAudio = true;
            if (!string.IsNullOrEmpty(profile.AudioFormat))
            {
                options.AudioFormat = YoutubeDLSharp.Options.AudioConversionFormat.Best;
            }
        }
        else
        {
            // Video format
            if (!string.IsNullOrEmpty(profile.VideoQuality))
            {
                if (profile.VideoQuality == "best")
                {
                    options.Format = "bestvideo+bestaudio/best";
                }
                else if (profile.VideoQuality == "worst")
                {
                    options.Format = "worstvideo+worstaudio/worst";
                }
                else
                {
                    // Parse resolution (e.g., "1080" -> "bestvideo[height<=1080]+bestaudio/best[height<=1080]")
                    var resolution = profile.VideoQuality.TrimEnd('p', 'P');
                    if (int.TryParse(resolution, out var resHeight))
                    {
                        options.Format = $"bestvideo[height<={resHeight}]+bestaudio/best[height<={resHeight}]";
                    }
                    else
                    {
                        options.Format = profile.VideoQuality;
                    }
                }
            }
            else
            {
                options.Format = "best";
            }

            // Merge output format
            if (!string.IsNullOrEmpty(profile.Format))
            {
                options.MergeOutputFormat = YoutubeDLSharp.Options.DownloadMergeFormat.Mp4;
            }
        }

        // Subtitle options
        // Note: These options may require specific yt-dlp configuration
        // if (!string.IsNullOrEmpty(profile.SubtitleLanguages) || profile.DownloadAllSubtitles)
        // {
        //     options.WriteSubtitles = true;

        //     if (profile.IncludeAutoGeneratedSubtitles)
        //     {
        //         options.WriteAutoSub = true;
        //     }

        //     if (profile.DownloadAllSubtitles)
        //     {
        //         options.SubLang = "all";
        //     }
        //     else if (!string.IsNullOrEmpty(profile.SubtitleLanguages))
        //     {
        //         options.SubLang = profile.SubtitleLanguages;
        //     }
        // }

        // Embedding options
        if (profile.EmbedSubtitles)
        {
            options.EmbedSubs = true;
        }

        if (profile.EmbedThumbnail)
        {
            options.EmbedThumbnail = true;
        }

        if (profile.EmbedMetadata)
        {
            options.EmbedMetadata = true;
        }

        // Custom output template
        if (!string.IsNullOrEmpty(profile.OutputTemplate))
        {
            options.Output = Path.Combine(_downloadFolder, profile.OutputTemplate);
        }

        // Custom arguments would need to be handled separately as YoutubeDLSharp
        // doesn't expose all yt-dlp options directly
        // They would be passed via the CustomArgs property if available

        return options;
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
