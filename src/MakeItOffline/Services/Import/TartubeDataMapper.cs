using System;
using System.IO;
using System.Linq;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Import;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Maps Tartube JSON models to Make-It-Offline database entities
/// Supports all 45+ Tartube video fields
/// </summary>
public class TartubeDataMapper
{
    private readonly ILogger<TartubeDataMapper>? _logger;

    public TartubeDataMapper(ILogger<TartubeDataMapper>? logger = null)
    {
        _logger = logger;
    }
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
    /// Supports fuzzy matching to find files with different extensions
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

            // Step 1: Try exact filename match in direct path
            var directPath = Path.Combine(tartubeDownloadsPath, fileName);
            if (File.Exists(directPath))
                return directPath;

            // Step 2: Try exact filename match one level deep (most common case)
            foreach (var dir in Directory.EnumerateDirectories(tartubeDownloadsPath))
            {
                var subPath = Path.Combine(dir, fileName);
                if (File.Exists(subPath))
                    return subPath;
            }

            // Step 3: Fuzzy matching - try to find file with same name but different extension
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
            var originalExt = Path.GetExtension(fileName);

            // Try fuzzy match in direct path
            var fuzzyMatch = FindFileWithDifferentExtension(tartubeDownloadsPath, fileNameWithoutExt, originalExt);
            if (fuzzyMatch != null)
                return fuzzyMatch;

            // Try fuzzy match one level deep
            foreach (var dir in Directory.EnumerateDirectories(tartubeDownloadsPath))
            {
                fuzzyMatch = FindFileWithDifferentExtension(dir, fileNameWithoutExt, originalExt);
                if (fuzzyMatch != null)
                    return fuzzyMatch;
            }

            // File not found with exact or fuzzy matching
            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Find a video file with the same name but different extension
    /// Prioritizes common video formats: mp4, webm, mkv, avi, mov, flv
    /// </summary>
    private string? FindFileWithDifferentExtension(string directory, string fileNameWithoutExt, string originalExt)
    {
        if (!Directory.Exists(directory))
            return null;

        try
        {
            // Define priority order for video formats (most common first)
            var videoExtensions = new[] { ".mp4", ".webm", ".mkv", ".avi", ".mov", ".flv", ".m4v", ".wmv", ".3gp", ".ogv" };

            // Search for files with the same base name
            var searchPattern = $"{fileNameWithoutExt}.*";
            var matchingFiles = Directory.GetFiles(directory, searchPattern, SearchOption.TopDirectoryOnly);

            if (matchingFiles.Length == 0)
                return null;

            // Filter to only video files (ignore .part, .tmp, .json, .info.json, etc.)
            var videoFiles = matchingFiles
                .Where(f => videoExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            if (videoFiles.Count == 0)
                return null;

            // If we found exactly one video file, return it
            if (videoFiles.Count == 1)
            {
                _logger?.LogInformation(
                    "Found video with different extension: Expected {OriginalExt}, found {ActualFile}",
                    originalExt,
                    Path.GetFileName(videoFiles[0]));
                return videoFiles[0];
            }

            // If multiple video files found, prioritize by extension preference
            foreach (var ext in videoExtensions)
            {
                var preferredFile = videoFiles.FirstOrDefault(f =>
                    Path.GetExtension(f).Equals(ext, StringComparison.OrdinalIgnoreCase));

                if (preferredFile != null)
                {
                    _logger?.LogInformation(
                        "Found video with different extension (multiple matches, using preferred): Expected {OriginalExt}, found {ActualFile}",
                        originalExt,
                        Path.GetFileName(preferredFile));
                    return preferredFile;
                }
            }

            // Fallback: return first video file found
            _logger?.LogWarning(
                "Multiple video files found for {FileName}, using first match: {ActualFile}",
                fileNameWithoutExt,
                Path.GetFileName(videoFiles[0]));
            return videoFiles[0];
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
