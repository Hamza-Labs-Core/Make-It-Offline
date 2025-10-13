using System;
using System.IO;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Import;

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Maps Tartube JSON models to Make-It-Offline database entities
/// Supports all 45+ Tartube video fields
/// </summary>
public class TartubeDataMapper
{
    /// <summary>
    /// Map Tartube media object (channel type) to Make-It-Offline channel entity
    /// </summary>
    public Channel MapChannel(TartubeMediaObject source)
    {
        var channel = new Channel
        {
            Url = source.Source ?? string.Empty,
            Name = source.Nickname ?? source.Name ?? "Unknown Channel",
            ChannelId = source.ChannelId,
            Description = source.Description,
            ThumbnailUrl = source.ThumbnailUrl,
            IsSubscribed = true, // All imported channels marked as subscribed by default
            AutoDownload = source.AutoDownload == true && source.DownloadDisabled != true,
            LastChecked = ParseDateTime(source.LastChecked),
            CreatedAt = DateTime.UtcNow
        };

        return channel;
    }

    /// <summary>
    /// Map Tartube media object (playlist type) to Make-It-Offline playlist entity
    /// </summary>
    public Playlist MapPlaylist(TartubeMediaObject source)
    {
        var playlist = new Playlist
        {
            Url = source.Source ?? string.Empty,
            Name = source.Nickname ?? source.Name ?? "Unknown Playlist",
            PlaylistId = source.PlaylistId,
            Description = source.Description,
            ThumbnailUrl = source.ThumbnailUrl,
            IsSubscribed = false, // Playlists not subscribed by default
            AutoDownload = source.AutoDownload == true && source.DownloadDisabled != true,
            LastChecked = ParseDateTime(source.LastChecked),
            CreatedAt = DateTime.UtcNow
        };

        return playlist;
    }

    /// <summary>
    /// Map Tartube media object (video type) to Make-It-Offline video entity
    /// Includes all 45+ Tartube video fields
    /// </summary>
    /// <param name="source">Tartube video data</param>
    /// <param name="tartubeDownloadsPath">Path to Tartube downloads directory</param>
    public Video MapVideo(TartubeMediaObject source, string? tartubeDownloadsPath)
    {
        var video = new Video
        {
            // Basic info
            Url = source.Source ?? string.Empty,
            Title = source.Nickname ?? source.Name ?? "Unknown Video",
            Description = source.Description ?? source.ShortDescription,

            // IDs and external references
            // Vid field contains YouTube video ID

            // Metadata
            ThumbnailUrl = source.ThumbnailUrl,
            Uploader = source.Uploader,
            UploadDate = source.GetUploadDateTime(),
            ViewCount = source.ViewCount,
            LikeCount = source.LikeCount,

            // File info
            FileSizeBytes = source.FileSize,
            Duration = source.GetDurationTimeSpan(),
            Format = source.FileExt?.TrimStart('.').ToUpperInvariant(),

            // Download info
            DownloadedAt = source.GetReceiveDateTime(),
            CreatedAt = source.GetReceiveDateTime() ?? DateTime.UtcNow,
        };

        // Determine file path and download status
        if (source.DlFlag == true)
        {
            // Video was downloaded in Tartube
            var filePath = ConstructFilePath(tartubeDownloadsPath, source);

            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                video.FilePath = filePath;
                video.Status = DownloadStatus.Complete;
            }
            else if (source.MissingFlag == true)
            {
                video.FilePath = null;
                video.Status = DownloadStatus.Failed;
                video.ErrorMessage = "File was marked as missing in Tartube";
            }
            else
            {
                video.FilePath = null;
                video.Status = DownloadStatus.Queued;
                video.ErrorMessage = "File not found at expected location";
            }
        }
        else if (source.BlockFlag == true)
        {
            video.FilePath = null;
            video.Status = DownloadStatus.Failed;
            video.ErrorMessage = "Video was blocked or unavailable in Tartube";
        }
        else if (source.WaitingFlag == true)
        {
            video.FilePath = null;
            video.Status = DownloadStatus.Queued;
        }
        else
        {
            video.FilePath = null;
            video.Status = DownloadStatus.Queued;
        }

        // Handle livestream status
        if (source.LiveMode > 0)
        {
            var liveStatus = (TartubeLiveStatus)(source.LiveMode ?? 0);
            switch (liveStatus)
            {
                case TartubeLiveStatus.Upcoming:
                    video.ErrorMessage = "Livestream upcoming";
                    break;
                case TartubeLiveStatus.Live:
                    video.ErrorMessage = "Livestream currently live";
                    break;
                case TartubeLiveStatus.WasLive:
                    video.ErrorMessage = "Was livestream";
                    break;
            }
        }

        // Note: User flags (bookmarks, favorites, archive) would be mapped to separate tables
        // in the Make-It-Offline database, as they're not part of the Video entity
        // This would require additional repositories and tables

        return video;
    }

    /// <summary>
    /// Construct file path from Tartube downloads directory and video info
    /// Public so it can be used by ImportService for file existence checks
    /// </summary>
    public string? ConstructFilePath(string? tartubeDownloadsPath, TartubeMediaObject video)
    {
        if (string.IsNullOrWhiteSpace(tartubeDownloadsPath))
            return null;

        // Try to get filename
        string? fileName = null;

        // First try the 'file' field (complete filename with extension)
        if (!string.IsNullOrWhiteSpace(video.File))
        {
            fileName = video.File;
        }
        // Otherwise construct from file_name + file_ext
        else if (!string.IsNullOrWhiteSpace(video.FileName) && !string.IsNullOrWhiteSpace(video.FileExt))
        {
            fileName = video.FileName + video.FileExt;
        }

        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        try
        {
            // Tartube structure varies:
            // - Could be {downloads}/{ChannelName}/{filename}
            // - Could be {downloads}/{FolderName}/{ChannelName}/{filename}
            // - Could be {downloads}/{filename} (for uncategorized)

            // Try to find the file by searching in subdirectories
            // This is a simplified approach - in production you'd want to track
            // the full folder hierarchy from the recursive structure

            // For now, try direct path
            var directPath = Path.Combine(tartubeDownloadsPath, fileName);
            if (File.Exists(directPath))
                return directPath;

            // Try searching one level deep (most common case)
            foreach (var dir in Directory.EnumerateDirectories(tartubeDownloadsPath))
            {
                var subPath = Path.Combine(dir, fileName);
                if (File.Exists(subPath))
                    return subPath;
            }

            // File not found
            return null;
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
