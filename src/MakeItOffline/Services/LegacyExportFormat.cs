using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Reads files written by the Export Data button before v0.3.18 (which wrote a format nothing could read back),
/// and turns them into a <see cref="LibraryExport"/> so they can be imported. Nothing writes this format any more.
/// </summary>
internal static class LegacyExportFormat
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The library in an old Export Data file, or null when it is not one.</summary>
    public static LibraryExport? TryRead(JsonElement root)
    {
        if (!root.TryGetProperty("videos", out _) && !root.TryGetProperty("Videos", out _))
            return null;
        var data = root.Deserialize<ExportData>(Options);
        if (data == null)
            return null;

        var channelUrls = data.Channels.Where(c => !string.IsNullOrWhiteSpace(c.Url)).GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Url);
        string? ChannelUrl(int? id) => id is int key && channelUrls.TryGetValue(key, out var url) ? url : null;

        return new LibraryExport
        {
            Metadata = new ExportMetadata
            {
                Version = $"Export Data {data.Version}",
                ExportedAt = data.ExportedAt,
                ApplicationVersion = data.AppVersion,
                VideoCount = data.Videos.Count,
                ChannelCount = data.Channels.Count,
                PlaylistCount = data.Playlists.Count,
                TagCount = data.Tags.Count,
                CollectionCount = data.Folders.Count,
                DownloadRuleCount = data.DownloadRules.Count,
                ScheduledDownloadCount = data.ScheduledDownloads.Count,
                Description = "Written by the old Export Data button"
            },
            Videos = data.Videos.Where(v => !string.IsNullOrWhiteSpace(v.Url)).Select(v => new ExportVideo
            {
                Url = v.Url,
                Title = string.IsNullOrWhiteSpace(v.Title) ? v.Url : v.Title,
                Description = v.Description,
                ThumbnailUrl = v.ThumbnailUrl,
                FilePath = v.LocalFilePath,
                Duration = v.Duration,
                Uploader = v.Uploader,
                UploadDate = v.UploadDate,
                ViewCount = v.ViewCount,
                Quality = v.Quality,
                FileSizeBytes = v.FileSizeBytes,
                Status = Enum.TryParse<Models.Data.DownloadStatus>(v.Status, true, out var status) ? status : Models.Data.DownloadStatus.Queued,
                ChannelUrl = ChannelUrl(v.ChannelId),
                IsFavorite = v.IsFavorite,
                CreatedAt = v.CreatedAt,
                DownloadedAt = v.DownloadedAt,
                TagNames = v.Tags
            }).ToList(),
            Channels = data.Channels.Where(c => !string.IsNullOrWhiteSpace(c.Url)).Select(c => new ExportChannel
            {
                Url = c.Url,
                Name = string.IsNullOrWhiteSpace(c.Name) ? c.Url : c.Name,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailUrl,
                AutoDownload = c.AutoDownload,
                IsSubscribed = c.IsSubscribed,
                LastChecked = c.LastCheckedAt,
                CreatedAt = c.CreatedAt
            }).ToList(),
            Playlists = data.Playlists.Where(p => !string.IsNullOrWhiteSpace(p.Url)).Select(p => new ExportPlaylist
            {
                Url = p.Url,
                Name = string.IsNullOrWhiteSpace(p.Title) ? p.Url : p.Title,
                Description = p.Description,
                ThumbnailUrl = p.ThumbnailUrl,
                AutoDownload = p.AutoDownload,
                IsSubscribed = p.IsSubscribed,
                ChannelUrl = ChannelUrl(p.ChannelId),
                LastChecked = p.LastCheckedAt,
                CreatedAt = p.CreatedAt
            }).ToList(),
            Tags = data.Tags.Where(t => !string.IsNullOrWhiteSpace(t.Name)).Select(t => new ExportTag { Name = t.Name, Color = t.Color }).ToList(),

            // Its "folders" were collections
            Collections = data.Folders.Where(f => !string.IsNullOrWhiteSpace(f.Name)).Select(f => new ExportCollection
            {
                Name = f.Name,
                Color = f.Color,
                Description = f.Description,
                CreatedAt = f.CreatedAt
            }).ToList(),
            DownloadRules = data.DownloadRules.Where(r => !string.IsNullOrWhiteSpace(r.Name)).Select(r => new ExportDownloadRule
            {
                Name = r.Name,
                IsEnabled = r.IsEnabled,
                Priority = r.Priority,
                LogicOperator = string.IsNullOrWhiteSpace(r.LogicOperator) ? "All" : r.LogicOperator,
                ConditionsJson = r.ConditionsJson ?? "[]",
                ActionsJson = r.ActionsJson ?? "{}"
            }).ToList(),
            ScheduledDownloads = data.ScheduledDownloads.Where(s => !string.IsNullOrWhiteSpace(s.Name)).Select(s => new ExportScheduledDownload
            {
                Name = s.Name,
                Url = s.Url,
                ChannelUrl = ChannelUrl(s.ChannelId),
                ScheduleType = string.IsNullOrWhiteSpace(s.ScheduleType) ? "Daily" : s.ScheduleType,
                CronExpression = s.CronExpression,
                NextRunTime = s.NextRunTime ?? DateTime.UtcNow.AddDays(1),
                IsEnabled = s.IsEnabled
            }).ToList()
        };
    }
}

#region The old Export Data format (read only)

/// <summary>An old Export Data file.</summary>
public class ExportData
{
    public DateTime ExportedAt { get; set; }
    public string Version { get; set; } = "1.0";
    public string AppVersion { get; set; } = string.Empty;
    public List<VideoExport> Videos { get; set; } = new();
    public List<ChannelExport> Channels { get; set; } = new();
    public List<PlaylistExport> Playlists { get; set; } = new();
    public List<TagExport> Tags { get; set; } = new();
    public List<FolderExport> Folders { get; set; } = new();
    public List<DownloadRuleExport> DownloadRules { get; set; } = new();
    public List<ScheduledDownloadExport> ScheduledDownloads { get; set; } = new();
}

public class VideoExport
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? LocalFilePath { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? Uploader { get; set; }
    public DateTime? UploadDate { get; set; }
    public long? ViewCount { get; set; }
    public string? Quality { get; set; }
    public long? FileSizeBytes { get; set; }
    public string Status { get; set; } = string.Empty;
    public int? ChannelId { get; set; }
    public bool IsFavorite { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DownloadedAt { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class ChannelExport
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public bool AutoDownload { get; set; }
    public bool IsSubscribed { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PlaylistExport
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public bool AutoDownload { get; set; }
    public bool IsSubscribed { get; set; }
    public int? ChannelId { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TagExport
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Color { get; set; }
}

public class FolderExport
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DownloadRuleExport
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public int Priority { get; set; }
    public string? ConditionsJson { get; set; }
    public string? ActionsJson { get; set; }
    public string LogicOperator { get; set; } = string.Empty;
}

public class ScheduledDownloadExport
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string ScheduleType { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime? NextRunTime { get; set; }
    public string? CronExpression { get; set; }
    public int? ChannelId { get; set; }
}

#endregion
