using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service interface for storage management operations
/// Provides functionality for analyzing disk usage, finding duplicates, and cleaning up orphaned files
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Get comprehensive storage statistics for the download folder
    /// Includes disk space, video counts, file sizes, and orphaned files
    /// </summary>
    /// <returns>StorageStatistics object with all metrics</returns>
    Task<StorageStatistics> GetStorageStatisticsAsync();

    /// <summary>
    /// Get video sizes grouped by folder
    /// Useful for understanding which folders consume the most space
    /// </summary>
    /// <returns>Dictionary mapping folder path to total size in bytes</returns>
    Task<Dictionary<string, long>> GetVideoSizesByFolderAsync();

    /// <summary>
    /// Get the N largest videos in the library
    /// Useful for identifying space-consuming videos for potential cleanup
    /// </summary>
    /// <param name="count">Number of videos to return</param>
    /// <returns>List of videos sorted by file size descending</returns>
    Task<List<Video>> GetLargestVideosAsync(int count);

    /// <summary>
    /// Get the N oldest videos by download date
    /// Useful for finding old videos that may be candidates for archival or deletion
    /// </summary>
    /// <param name="count">Number of videos to return</param>
    /// <returns>List of videos sorted by download date ascending</returns>
    Task<List<Video>> GetOldestVideosAsync(int count);

    /// <summary>
    /// Find duplicate videos based on file hash
    /// Returns groups of videos that have identical file content
    /// </summary>
    /// <returns>List of video groups where each group contains duplicate videos</returns>
    Task<List<List<Video>>> GetDuplicatesByHashAsync();

    /// <summary>
    /// Clean up orphaned files (files on disk not referenced in database)
    /// Removes video files, thumbnails, and subtitles that aren't tracked in the database
    /// </summary>
    /// <returns>Number of orphaned files deleted</returns>
    Task<int> CleanupOrphanedFilesAsync();

    /// <summary>
    /// Clean up missing videos (database entries with no corresponding file on disk)
    /// Removes or marks database records for videos whose files have been deleted
    /// </summary>
    /// <returns>Number of database entries cleaned up</returns>
    Task<int> CleanupMissingVideosAsync();

    /// <summary>
    /// Calculate total size of a folder and its contents recursively
    /// Useful for understanding folder-level disk usage
    /// </summary>
    /// <param name="path">Path to the folder</param>
    /// <returns>Total size in bytes</returns>
    Task<long> CalculateFolderSizeAsync(string path);
}
