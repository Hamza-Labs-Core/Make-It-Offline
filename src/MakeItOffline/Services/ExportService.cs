using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for exporting application data to JSON format
/// </summary>
public class ExportService
{
    private readonly ILoggerService _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public ExportService()
    {
        _logger = LoggerService.ForContext<ExportService>();
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };
    }

    /// <summary>A schedule as it is exported: its targets, mode, repeat and limits.</summary>
    internal static ScheduledDownloadExport ToExport(Models.Data.ScheduledDownload s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Url = s.Url,
        ScheduleType = s.ScheduleType.ToString(),
        IsEnabled = s.IsEnabled,
        NextRunTime = s.NextRunTime,
        CronExpression = s.CronExpression,
        ChannelId = s.ChannelId,
        TargetKind = s.EffectiveTargetKind.ToString(),
        Targets = s.ChosenTargets.Select(t => new ScheduledDownloadTargetExport { ChannelId = t.ChannelId, PlaylistId = t.PlaylistId }).ToList(),
        Mode = s.Mode.ToString(),
        IntervalMinutes = s.IntervalMinutes,
        Weekdays = s.Weekdays.ToString(),
        LimitVideos = s.LimitVideos,
        LimitMegabytes = s.LimitMegabytes,
        LimitMinutes = s.LimitMinutes
    };

    /// <summary>The options exports are written with.</summary>
    internal JsonSerializerOptions JsonOptions => _jsonOptions;

    /// <summary>
    /// Export all library data to a JSON file
    /// </summary>
    public async Task<ExportResult> ExportAllDataAsync(string exportPath)
    {
        var result = new ExportResult { ExportPath = exportPath };
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Starting full data export to: {Path}", exportPath);

            using var context = new MakeItOfflineDbContext();

            var exportData = new ExportData
            {
                ExportedAt = DateTime.UtcNow,
                Version = "1.0",
                AppVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0"
            };

            // Export Videos
            var videos = await context.Videos
                .AsNoTracking()
                .Include(v => v.Tags)
                .Include(v => v.SubtitleFiles)
                .ToListAsync();
            exportData.Videos = videos.Select(v => new VideoExport
            {
                Id = v.Id,
                Url = v.Url,
                Title = v.Title,
                Description = v.Description,
                ThumbnailUrl = v.ThumbnailUrl,
                LocalFilePath = v.FilePath,
                Duration = v.Duration,
                Uploader = v.Uploader,
                UploadDate = v.UploadDate,
                ViewCount = v.ViewCount,
                Quality = v.Quality,
                FileSizeBytes = v.FileSizeBytes,
                Status = v.Status.ToString(),
                ChannelId = v.ChannelId,
                IsFavorite = v.IsFavorite,
                CreatedAt = v.CreatedAt,
                DownloadedAt = v.DownloadedAt,
                Tags = v.Tags.Select(t => t.Name).ToList()
            }).ToList();
            result.VideosExported = exportData.Videos.Count;

            // Export Channels
            var channels = await context.Channels.AsNoTracking().ToListAsync();
            exportData.Channels = channels.Select(c => new ChannelExport
            {
                Id = c.Id,
                Url = c.Url,
                Name = c.Name,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailUrl,
                AutoDownload = c.AutoDownload,
                IsSubscribed = c.IsSubscribed,
                LastCheckedAt = c.LastChecked,
                CreatedAt = c.CreatedAt
            }).ToList();
            result.ChannelsExported = exportData.Channels.Count;

            // Export Playlists
            var playlists = await context.Playlists.AsNoTracking().ToListAsync();
            exportData.Playlists = playlists.Select(p => new PlaylistExport
            {
                Id = p.Id,
                Url = p.Url,
                Title = p.Name,
                Description = p.Description,
                ThumbnailUrl = p.ThumbnailUrl,
                AutoDownload = p.AutoDownload,
                IsSubscribed = p.IsSubscribed,
                ChannelId = p.ChannelId,
                LastCheckedAt = p.LastChecked,
                CreatedAt = p.CreatedAt
            }).ToList();
            result.PlaylistsExported = exportData.Playlists.Count;

            // Export Tags
            var tags = await context.Tags.AsNoTracking().ToListAsync();
            exportData.Tags = tags.Select(t => new TagExport
            {
                Id = t.Id,
                Name = t.Name,
                Color = t.Color
            }).ToList();
            result.TagsExported = exportData.Tags.Count;

            // Export Collections/Folders
            var folders = await context.Collections.AsNoTracking().ToListAsync();
            exportData.Folders = folders.Select(f => new FolderExport
            {
                Id = f.Id,
                Name = f.Name,
                Color = f.Color,
                Description = f.Description,
                CreatedAt = f.CreatedAt
            }).ToList();
            result.FoldersExported = exportData.Folders.Count;

            // Export Download Rules
            var rules = await context.DownloadRules.AsNoTracking().ToListAsync();
            exportData.DownloadRules = rules.Select(r => new DownloadRuleExport
            {
                Id = r.Id,
                Name = r.Name,
                IsEnabled = r.IsEnabled,
                Priority = r.Priority,
                ConditionsJson = r.ConditionsJson,
                ActionsJson = r.ActionsJson,
                LogicOperator = r.LogicOperator.ToString()
            }).ToList();
            result.RulesExported = exportData.DownloadRules.Count;

            // Export Scheduled Downloads
            var schedules = await context.ScheduledDownloads.AsNoTracking().Include(s => s.Targets).ToListAsync();
            exportData.ScheduledDownloads = schedules.Select(ToExport).ToList();
            result.SchedulesExported = exportData.ScheduledDownloads.Count;

            // Write to file
            var json = JsonSerializer.Serialize(exportData, _jsonOptions);
            await File.WriteAllTextAsync(exportPath, json);

            stopwatch.Stop();
            result.Success = true;
            result.Message = $"Export completed successfully in {stopwatch.ElapsedMilliseconds}ms";

            _logger.LogInformation("Data export completed: {Videos} videos, {Channels} channels, {Playlists} playlists, {Tags} tags, {Folders} folders, {Rules} rules, {Schedules} schedules",
                result.VideosExported, result.ChannelsExported, result.PlaylistsExported,
                result.TagsExported, result.FoldersExported, result.RulesExported, result.SchedulesExported);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Success = false;
            result.Message = $"Export failed: {ex.Message}";
            _logger.LogError(ex, "Failed to export data");
        }

        return result;
    }

    /// <summary>
    /// Get the default export filename with timestamp
    /// </summary>
    public static string GetDefaultExportFileName()
    {
        return $"make-it-offline-export-{DateTime.Now:yyyy-MM-dd-HHmmss}.json";
    }
}

#region Export Data Models

public class ExportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string ExportPath { get; set; } = string.Empty;
    public int VideosExported { get; set; }
    public int ChannelsExported { get; set; }
    public int PlaylistsExported { get; set; }
    public int TagsExported { get; set; }
    public int FoldersExported { get; set; }
    public int RulesExported { get; set; }
    public int SchedulesExported { get; set; }
}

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

    /// <summary>Chosen, All or Url.</summary>
    public string TargetKind { get; set; } = string.Empty;

    /// <summary>The channels and playlists it checks when the target kind is Chosen.</summary>
    public List<ScheduledDownloadTargetExport> Targets { get; set; } = new();

    /// <summary>CheckAndDownload or CheckOnly.</summary>
    public string Mode { get; set; } = string.Empty;

    public int IntervalMinutes { get; set; }

    /// <summary>The days of a weekly schedule, e.g. "Monday, Friday"; "None" is the day of its date.</summary>
    public string Weekdays { get; set; } = string.Empty;

    public int? LimitVideos { get; set; }
    public int? LimitMegabytes { get; set; }
    public int? LimitMinutes { get; set; }
}

public class ScheduledDownloadTargetExport
{
    public int? ChannelId { get; set; }
    public int? PlaylistId { get; set; }
}

#endregion
