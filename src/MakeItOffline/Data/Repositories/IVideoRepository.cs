using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Sort options for video queries
/// </summary>
public enum VideoSortBy
{
    DateDownloaded,
    DateCreated,
    Title,
    FileSize,
    Duration,
    Uploader,
    HasThumbnail
}

/// <summary>
/// Repository interface for Video entity operations
/// </summary>
public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(int id);
    /// <summary>
    /// Get video by ID with change tracking enabled for editing navigation collections.
    /// </summary>
    Task<Video?> GetByIdForEditAsync(int id);
    Task<Video?> GetByUrlAsync(string url);

    /// <summary>
    /// Download folder of a playlist containing the video, if any playlist has one (alphabetical by name when several do).
    /// </summary>
    Task<string?> GetPlaylistDownloadFolderAsync(int videoId);

    /// <summary>
    /// The folder holding most of a channel's downloaded videos, ignoring files inside the app's own
    /// download folder, or null when it has none elsewhere.
    /// </summary>
    Task<string?> GetChannelVideosFolderAsync(int channelId, string? appDownloadFolder);
    /// <summary>
    /// Check if a video with the given video ID is downloaded (status = Complete).
    /// Searches for URLs containing the video ID.
    /// </summary>
    Task<bool> IsDownloadedByVideoIdAsync(string videoId);
    Task<IEnumerable<Video>> GetAllAsync();
    Task<IEnumerable<Video>> GetByStatusAsync(DownloadStatus status);
    Task<IEnumerable<Video>> GetByChannelIdAsync(int channelId);
    Task<Video> AddAsync(Video video);

    Task<int> AddBatchAsync(IEnumerable<Video> videos);
    Task<int> UpdateBatchAsync(IEnumerable<Video> videos);
    Task<HashSet<string>> GetExistingUrlsAsync();
    Task<Video> UpdateAsync(Video video);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(string url);

    // Pagination and search methods for library browser
    Task<IEnumerable<Video>> GetPagedAsync(
        int skip,
        int take,
        VideoSortBy sortBy = VideoSortBy.DateDownloaded,
        bool descending = true,
        DownloadStatus? statusFilter = null);

    Task<IEnumerable<Video>> SearchPagedAsync(
        string searchQuery,
        int skip,
        int take,
        VideoSortBy sortBy = VideoSortBy.DateDownloaded,
        bool descending = true,
        DownloadStatus? statusFilter = null);

    Task<int> GetTotalCountAsync(DownloadStatus? statusFilter = null);
    Task<int> GetSearchCountAsync(string searchQuery, DownloadStatus? statusFilter = null);

    // Tag-related methods for video-tag relationships
    Task<IEnumerable<Video>> GetByIdsAsync(IEnumerable<int> ids);
    Task UpdateTagsAsync(int videoId, IEnumerable<int> tagIds);

    // Favorites methods
    Task<IEnumerable<Video>> GetFavoritesAsync(int skip, int take);
    Task<int> GetFavoritesCountAsync();
    Task ToggleFavoriteAsync(int videoId);
}
