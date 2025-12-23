using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service interface for managing video archive operations
/// Handles moving videos to/from archive storage and tracking archive state
/// </summary>
public interface IArchiveService
{
    /// <summary>
    /// Archives a video by moving its files to the archive folder
    /// </summary>
    /// <param name="videoId">The ID of the video to archive</param>
    /// <param name="archivePath">Optional custom archive path. If null, uses default archive folder</param>
    /// <returns>Task representing the async operation</returns>
    /// <exception cref="InvalidOperationException">Thrown if video is not found, already archived, or has no file</exception>
    Task ArchiveVideoAsync(int videoId, string? archivePath = null);

    /// <summary>
    /// Unarchives a video by moving its files back to the download folder
    /// </summary>
    /// <param name="videoId">The ID of the video to unarchive</param>
    /// <returns>Task representing the async operation</returns>
    /// <exception cref="InvalidOperationException">Thrown if video is not found or not archived</exception>
    Task UnarchiveVideoAsync(int videoId);

    /// <summary>
    /// Gets all archived videos
    /// </summary>
    /// <returns>Collection of archived videos</returns>
    Task<IEnumerable<Video>> GetArchivedVideosAsync();

    /// <summary>
    /// Gets statistics about archived content
    /// </summary>
    /// <returns>Archive statistics including count and total size</returns>
    Task<ArchiveStatistics> GetArchiveStatisticsAsync();

    /// <summary>
    /// Archives multiple videos in a batch operation
    /// </summary>
    /// <param name="videoIds">Collection of video IDs to archive</param>
    /// <param name="archivePath">Optional custom archive path for all videos</param>
    /// <param name="progress">Optional progress reporting</param>
    /// <returns>Number of videos successfully archived</returns>
    Task<int> BulkArchiveAsync(
        IEnumerable<int> videoIds,
        string? archivePath = null,
        IProgress<BatchOperationProgress>? progress = null);

    /// <summary>
    /// Unarchives multiple videos in a batch operation
    /// </summary>
    /// <param name="videoIds">Collection of video IDs to unarchive</param>
    /// <param name="progress">Optional progress reporting</param>
    /// <returns>Number of videos successfully unarchived</returns>
    Task<int> BulkUnarchiveAsync(
        IEnumerable<int> videoIds,
        IProgress<BatchOperationProgress>? progress = null);

    /// <summary>
    /// Sets the default archive folder path
    /// </summary>
    /// <param name="path">The new archive folder path</param>
    /// <returns>Task representing the async operation</returns>
    /// <exception cref="ArgumentException">Thrown if path is null or empty</exception>
    Task SetArchiveFolderAsync(string path);

    /// <summary>
    /// Verifies that all archived video files exist on disk
    /// </summary>
    /// <returns>Integrity verification result</returns>
    Task<ArchiveIntegrityResult> VerifyArchiveIntegrityAsync();
}

/// <summary>
/// Statistics about archived content
/// </summary>
public class ArchiveStatistics
{
    /// <summary>
    /// Total number of archived videos
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Total size of archived videos in bytes
    /// </summary>
    public long TotalSizeBytes { get; set; }
}

/// <summary>
/// Result of archive integrity verification
/// </summary>
public class ArchiveIntegrityResult
{
    /// <summary>
    /// Indicates whether all archived files exist
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Total number of videos checked
    /// </summary>
    public int TotalVideosChecked { get; set; }

    /// <summary>
    /// List of missing files
    /// </summary>
    public List<MissingFileInfo> MissingFiles { get; set; } = new List<MissingFileInfo>();
}

/// <summary>
/// Information about a missing archived file
/// </summary>
public class MissingFileInfo
{
    /// <summary>
    /// Video ID
    /// </summary>
    public int VideoId { get; set; }

    /// <summary>
    /// Video title
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Expected file path
    /// </summary>
    public string FilePath { get; set; } = string.Empty;
}
