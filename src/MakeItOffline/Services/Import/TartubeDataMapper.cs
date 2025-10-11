using System;
using System.IO;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Import;

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Maps Tartube JSON models to Make-It-Offline database entities
/// </summary>
public class TartubeDataMapper
{
    /// <summary>
    /// Map Tartube channel to Make-It-Offline channel entity
    /// </summary>
    public Channel MapChannel(TartubeChannel source)
    {
        var channel = new Channel
        {
            Url = source.Url ?? string.Empty,
            Name = source.Nickname ?? source.Name ?? "Unknown Channel",
            ChannelId = source.ChannelId,
            Description = source.Description,
            ThumbnailUrl = source.ThumbnailUrl,
            SubscriberCount = source.SubscriberCount,
            IsSubscribed = true, // All imported channels marked as subscribed by default
            AutoDownload = source.AutoDownload && !source.DownloadDisabled,
            LastChecked = ParseDateTime(source.LastChecked),
            CreatedAt = DateTime.UtcNow
        };

        return channel;
    }

    /// <summary>
    /// Map Tartube playlist to Make-It-Offline playlist entity
    /// </summary>
    public Playlist MapPlaylist(TartubePlaylist source)
    {
        var playlist = new Playlist
        {
            Url = source.Url ?? string.Empty,
            Name = source.Nickname ?? source.Name ?? "Unknown Playlist",
            PlaylistId = source.PlaylistId,
            Description = source.Description,
            ThumbnailUrl = source.ThumbnailUrl,
            IsSubscribed = false, // Playlists not subscribed by default
            AutoDownload = source.AutoDownload && !source.DownloadDisabled,
            LastChecked = ParseDateTime(source.LastChecked),
            CreatedAt = DateTime.UtcNow
        };

        return playlist;
    }

    /// <summary>
    /// Map Tartube video to Make-It-Offline video entity
    /// </summary>
    /// <param name="source">Tartube video data</param>
    /// <param name="tartubeDownloadsPath">Path to Tartube downloads directory</param>
    /// <param name="channelName">Name of parent channel (for path construction)</param>
    public Video MapVideo(TartubeVideo source, string? tartubeDownloadsPath, string? channelName)
    {
        var video = new Video
        {
            Url = source.Url ?? string.Empty,
            Title = source.Title ?? source.Name ?? "Unknown Video",
            Description = source.Description,
            ThumbnailUrl = source.ThumbnailUrl,
            FileSizeBytes = source.FileSizeBytes,
            Duration = source.Duration.HasValue ? TimeSpan.FromSeconds(source.Duration.Value) : null,
            Format = source.FileExtension?.ToUpperInvariant(),
            Uploader = source.Uploader,
            UploadDate = ParseDateTimeFallback(source.UploadDate, source.UploadTimestamp),
            ViewCount = source.ViewCount,
            LikeCount = source.LikeCount,
            CreatedAt = ParseDateTimeFallback(source.DownloadDate, source.DownloadTimestamp) ?? DateTime.UtcNow,
            DownloadedAt = ParseDateTimeFallback(source.DownloadDate, source.DownloadTimestamp)
        };

        // Determine file path and status
        if (source.IsDownloaded && !string.IsNullOrEmpty(source.FileName))
        {
            var filePath = ConstructFilePath(tartubeDownloadsPath, channelName, source.FileName);
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                video.FilePath = filePath;
                video.Status = DownloadStatus.Complete;
            }
            else
            {
                video.FilePath = null;
                video.Status = source.IsBlocked ? DownloadStatus.Failed : DownloadStatus.Queued;
            }
        }
        else if (source.IsBlocked)
        {
            video.FilePath = null;
            video.Status = DownloadStatus.Failed;
            video.ErrorMessage = "Video was blocked or unavailable in Tartube";
        }
        else
        {
            video.FilePath = null;
            video.Status = DownloadStatus.Queued;
        }

        return video;
    }

    /// <summary>
    /// Construct file path from Tartube downloads directory and channel/video info
    /// </summary>
    private string? ConstructFilePath(string? tartubeDownloadsPath, string? channelName, string fileName)
    {
        if (string.IsNullOrWhiteSpace(tartubeDownloadsPath) || string.IsNullOrWhiteSpace(fileName))
            return null;

        try
        {
            // Tartube structure: {downloads}/{ChannelName}/{filename}
            if (!string.IsNullOrWhiteSpace(channelName))
            {
                return Path.Combine(tartubeDownloadsPath, channelName, fileName);
            }
            else
            {
                // No channel name, try root downloads folder
                return Path.Combine(tartubeDownloadsPath, fileName);
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Parse ISO 8601 datetime string
    /// </summary>
    private DateTime? ParseDateTime(string? isoString)
    {
        if (string.IsNullOrWhiteSpace(isoString))
            return null;

        if (DateTime.TryParse(isoString, out var result))
            return result;

        return null;
    }

    /// <summary>
    /// Parse datetime from ISO string or Unix timestamp
    /// </summary>
    private DateTime? ParseDateTimeFallback(string? isoString, long? timestamp)
    {
        // Try ISO string first
        var result = ParseDateTime(isoString);
        if (result.HasValue)
            return result;

        // Fallback to Unix timestamp
        if (timestamp.HasValue)
        {
            try
            {
                return DateTimeOffset.FromUnixTimeSeconds(timestamp.Value).DateTime;
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// Validate URL format
    /// </summary>
    public bool IsValidUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
            && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }
}
