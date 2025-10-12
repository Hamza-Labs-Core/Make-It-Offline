using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MakeItOffline.Avalonia.Models.Import;

/// <summary>
/// Root object for Tartube JSON export format
/// </summary>
public class TartubeExport
{
    [JsonPropertyName("version")]
    public required string Version { get; set; }

    [JsonPropertyName("source")]
    public required string Source { get; set; }

    [JsonPropertyName("tartubeVersion")]
    public string? TartubeVersion { get; set; }

    [JsonPropertyName("exportDate")]
    public string? ExportDate { get; set; }

    [JsonPropertyName("exportTime")]
    public string? ExportTime { get; set; }

    [JsonPropertyName("channels")]
    public List<TartubeChannel> Channels { get; set; } = new();

    [JsonPropertyName("playlists")]
    public List<TartubePlaylist> Playlists { get; set; } = new();

    [JsonPropertyName("videos")]
    public List<TartubeVideo> Videos { get; set; } = new();
}

/// <summary>
/// Channel object from Tartube export
/// </summary>
public class TartubeChannel
{
    [JsonPropertyName("dbid")]
    public int Dbid { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("channelId")]
    public string? ChannelId { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("thumbnailUrl")]
    public string? ThumbnailUrl { get; set; }

    [JsonPropertyName("subscriberCount")]
    public long? SubscriberCount { get; set; }

    [JsonPropertyName("rss")]
    public string? Rss { get; set; }

    [JsonPropertyName("parentDbid")]
    public int? ParentDbid { get; set; }

    [JsonPropertyName("downloadDisabled")]
    public bool DownloadDisabled { get; set; }

    [JsonPropertyName("autoDownload")]
    public bool AutoDownload { get; set; }

    [JsonPropertyName("lastChecked")]
    public string? LastChecked { get; set; }
}

/// <summary>
/// Playlist object from Tartube export
/// </summary>
public class TartubePlaylist
{
    [JsonPropertyName("dbid")]
    public int Dbid { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("playlistId")]
    public string? PlaylistId { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("thumbnailUrl")]
    public string? ThumbnailUrl { get; set; }

    [JsonPropertyName("parentDbid")]
    public int? ParentDbid { get; set; }

    [JsonPropertyName("channelDbid")]
    public int? ChannelDbid { get; set; }

    [JsonPropertyName("downloadDisabled")]
    public bool DownloadDisabled { get; set; }

    [JsonPropertyName("autoDownload")]
    public bool AutoDownload { get; set; }

    [JsonPropertyName("lastChecked")]
    public string? LastChecked { get; set; }
}

/// <summary>
/// Video object from Tartube export
/// </summary>
public class TartubeVideo
{
    [JsonPropertyName("dbid")]
    public int Dbid { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("videoId")]
    public string? VideoId { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("thumbnailUrl")]
    public string? ThumbnailUrl { get; set; }

    [JsonPropertyName("channelDbid")]
    public int? ChannelDbid { get; set; }

    [JsonPropertyName("playlistDbids")]
    public List<int> PlaylistDbids { get; set; } = new();

    [JsonPropertyName("fileName")]
    public string? FileName { get; set; }

    [JsonPropertyName("fileExtension")]
    public string? FileExtension { get; set; }

    [JsonPropertyName("fileSizeBytes")]
    public long? FileSizeBytes { get; set; }

    [JsonPropertyName("duration")]
    public int? Duration { get; set; }

    [JsonPropertyName("uploadDate")]
    public string? UploadDate { get; set; }

    [JsonPropertyName("uploadTimestamp")]
    public long? UploadTimestamp { get; set; }

    [JsonPropertyName("downloadDate")]
    public string? DownloadDate { get; set; }

    [JsonPropertyName("downloadTimestamp")]
    public long? DownloadTimestamp { get; set; }

    [JsonPropertyName("uploader")]
    public string? Uploader { get; set; }

    [JsonPropertyName("uploaderUrl")]
    public string? UploaderUrl { get; set; }

    [JsonPropertyName("viewCount")]
    public long? ViewCount { get; set; }

    [JsonPropertyName("likeCount")]
    public long? LikeCount { get; set; }

    [JsonPropertyName("isDownloaded")]
    public bool IsDownloaded { get; set; }

    [JsonPropertyName("isLivestream")]
    public bool IsLivestream { get; set; }

    [JsonPropertyName("wasLivestream")]
    public bool WasLivestream { get; set; }

    [JsonPropertyName("isBlocked")]
    public bool IsBlocked { get; set; }

    [JsonPropertyName("isClip")]
    public bool IsClip { get; set; }

    [JsonPropertyName("index")]
    public int? Index { get; set; }
}
