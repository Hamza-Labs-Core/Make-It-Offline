using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Strategy for handling conflicts during import
/// </summary>
public enum ImportMergeStrategy
{
    /// <summary>
    /// Skip items that already exist (based on URL/name)
    /// </summary>
    Skip,

    /// <summary>
    /// Overwrite existing items with imported data
    /// </summary>
    Overwrite,

    /// <summary>
    /// Merge data, keeping newer timestamps and combining collections
    /// </summary>
    Merge
}

/// <summary>
/// Result of a library import operation
/// </summary>
public class ImportResult
{
    /// <summary>
    /// Whether the import was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if import failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// When the import completed
    /// </summary>
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Statistics about imported items
    /// </summary>
    public ImportStatistics Statistics { get; set; } = new();

    /// <summary>
    /// Warnings encountered during import (non-fatal issues)
    /// </summary>
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Statistics about what was imported
/// </summary>
public class ImportStatistics
{
    public int VideosImported { get; set; }
    public int VideosSkipped { get; set; }
    public int VideosUpdated { get; set; }

    public int ChannelsImported { get; set; }
    public int ChannelsSkipped { get; set; }
    public int ChannelsUpdated { get; set; }

    public int PlaylistsImported { get; set; }
    public int PlaylistsSkipped { get; set; }
    public int PlaylistsUpdated { get; set; }

    public int TagsImported { get; set; }
    public int TagsSkipped { get; set; }
    public int TagsUpdated { get; set; }

    public int CollectionsImported { get; set; }
    public int CollectionsSkipped { get; set; }
    public int CollectionsUpdated { get; set; }

    public int DownloadProfilesImported { get; set; }
    public int DownloadProfilesSkipped { get; set; }
    public int DownloadProfilesUpdated { get; set; }

    public int FoldersImported { get; set; }
    public int FoldersSkipped { get; set; }

    public int DownloadRulesImported { get; set; }
    public int DownloadRulesSkipped { get; set; }
    public int DownloadRulesUpdated { get; set; }

    public int SchedulesImported { get; set; }
    public int SchedulesSkipped { get; set; }
    public int SchedulesUpdated { get; set; }

    /// <summary>Items that could not be imported (each also in the warnings).</summary>
    public int Failed { get; set; }

    /// <summary>
    /// Total items imported (sum of all imported counts)
    /// </summary>
    public int TotalImported => VideosImported + ChannelsImported + PlaylistsImported +
                                 TagsImported + CollectionsImported + DownloadProfilesImported +
                                 FoldersImported + DownloadRulesImported + SchedulesImported;

    /// <summary>
    /// Total items skipped (sum of all skipped counts)
    /// </summary>
    public int TotalSkipped => VideosSkipped + ChannelsSkipped + PlaylistsSkipped +
                                TagsSkipped + CollectionsSkipped + DownloadProfilesSkipped +
                                FoldersSkipped + DownloadRulesSkipped + SchedulesSkipped;

    /// <summary>
    /// Total items updated (sum of all updated counts)
    /// </summary>
    public int TotalUpdated => VideosUpdated + ChannelsUpdated + PlaylistsUpdated +
                                TagsUpdated + CollectionsUpdated + DownloadProfilesUpdated +
                                DownloadRulesUpdated + SchedulesUpdated;
}
