using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Video entity operations
/// </summary>
public class VideoRepository : IVideoRepository
{
    private readonly MakeItOfflineDbContext _context;
    private readonly VideoCacheService? _cacheService;

    public VideoRepository(MakeItOfflineDbContext context, VideoCacheService? cacheService = null)
    {
        _context = context;
        _cacheService = cacheService;
    }

    public async Task<Video?> GetByIdAsync(int id)
    {
        return await _context.Videos
            .AsNoTracking()  // Performance: Read-only query
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Include(v => v.SubtitleFiles)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    /// <summary>
    /// Get video by ID with change tracking enabled for editing operations.
    /// Use this when you need to modify navigation collections (Tags, Collections).
    /// </summary>
    public async Task<Video?> GetByIdForEditAsync(int id)
    {
        // Check if entity is already tracked to avoid conflicts
        var localEntry = _context.ChangeTracker.Entries<Video>()
            .FirstOrDefault(e => e.Entity.Id == id);

        if (localEntry != null)
        {
            // Load navigation properties if not already loaded
            await _context.Entry(localEntry.Entity).Collection(v => v.Tags).LoadAsync();
            await _context.Entry(localEntry.Entity).Collection(v => v.SubtitleFiles).LoadAsync();
            if (localEntry.Entity.ChannelId.HasValue)
            {
                await _context.Entry(localEntry.Entity).Reference(v => v.Channel).LoadAsync();
            }
            return localEntry.Entity;
        }

        return await _context.Videos
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Include(v => v.SubtitleFiles)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Video?> GetByUrlAsync(string url)
    {
        return await _context.Videos
            .AsNoTracking()  // Performance: Read-only query
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Include(v => v.SubtitleFiles)
            .FirstOrDefaultAsync(v => v.Url == url);
    }

    public async Task<bool> IsDownloadedByVideoIdAsync(string videoId)
    {
        if (string.IsNullOrEmpty(videoId))
            return false;

        // Check if any video URL contains this video ID AND has Complete status
        // This handles different URL formats: youtube.com/watch?v=ID, youtu.be/ID, etc.
        return await _context.Videos
            .AsNoTracking()
            .AnyAsync(v => v.Url != null &&
                          v.Url.Contains(videoId) &&
                          v.Status == DownloadStatus.Complete);
    }

    public async Task<IEnumerable<Video>> GetAllAsync()
    {
        return await _context.Videos
            .AsNoTracking()  // Performance: Read-only query
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Video>> GetByStatusAsync(DownloadStatus status)
    {
        return await _context.Videos
            .AsNoTracking()  // Performance: Read-only query
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Where(v => v.Status == status)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Video>> GetByChannelIdAsync(int channelId)
    {
        return await _context.Videos
            .AsNoTracking()  // Performance: Read-only query
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Where(v => v.ChannelId == channelId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
    }

    public async Task<Video> AddAsync(Video video)
    {
        _context.Videos.Add(video);
        await _context.SaveChangesAsync();

        // Invalidate cache after adding new video
        _cacheService?.InvalidateGroup("videos");
        _cacheService?.InvalidateGroup("counts");

        return video;
    }


    /// <summary>
    /// Adds multiple videos in a single transaction for better performance.
    /// </summary>
    public async Task<int> AddBatchAsync(IEnumerable<Video> videos)
    {
        var videoList = videos.ToList();
        if (videoList.Count == 0) return 0;

        _context.Videos.AddRange(videoList);
        var count = await _context.SaveChangesAsync();

        // Invalidate cache after adding videos
        _cacheService?.InvalidateGroup("videos");
        _cacheService?.InvalidateGroup("counts");

        return count;
    }

    /// <summary>
    /// Updates multiple videos in a single transaction for better performance.
    /// Used for bulk re-scanning file paths or metadata updates.
    /// </summary>
    public async Task<int> UpdateBatchAsync(IEnumerable<Video> videos)
    {
        var videoList = videos.ToList();
        if (videoList.Count == 0) return 0;

        _context.Videos.UpdateRange(videoList);
        var count = await _context.SaveChangesAsync();

        // Invalidate cache after updating videos
        _cacheService?.InvalidateGroup("videos");
        _cacheService?.InvalidateGroup("counts");

        return count;
    }

    /// <summary>
    /// Gets a set of existing URLs for faster duplicate checking during bulk imports.
    /// </summary>
    public async Task<HashSet<string>> GetExistingUrlsAsync()
    {
        var urls = await _context.Videos
            .Select(v => v.Url)
            .ToListAsync();
        return new HashSet<string>(urls, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<Video> UpdateAsync(Video video)
    {
        _context.Videos.Update(video);
        await _context.SaveChangesAsync();

        // Invalidate cache after updating video
        _cacheService?.InvalidateGroup("videos");
        _cacheService?.InvalidateGroup("counts");

        return video;
    }

    public async Task DeleteAsync(int id)
    {
        var video = await _context.Videos.FindAsync(id);
        if (video != null)
        {
            _context.Videos.Remove(video);
            await _context.SaveChangesAsync();

            // Invalidate cache after deleting video
            _cacheService?.InvalidateGroup("videos");
            _cacheService?.InvalidateGroup("counts");
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        return await _context.Videos.AnyAsync(v => v.Url == url);
    }

    public async Task<IEnumerable<Video>> GetPagedAsync(
        int skip,
        int take,
        VideoSortBy sortBy = VideoSortBy.DateDownloaded,
        bool descending = true,
        DownloadStatus? statusFilter = null)
    {
        var query = _context.Videos
            .AsNoTracking()  // Performance: Read-only query, no change tracking needed
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .AsQueryable();

        // Apply status filter if provided
        if (statusFilter.HasValue)
        {
            query = query.Where(v => v.Status == statusFilter.Value);
        }

        // Apply sorting
        query = ApplySorting(query, sortBy, descending);

        // Apply pagination
        return await query
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<IEnumerable<Video>> SearchPagedAsync(
        string searchQuery,
        int skip,
        int take,
        VideoSortBy sortBy = VideoSortBy.DateDownloaded,
        bool descending = true,
        DownloadStatus? statusFilter = null)
    {
        var query = _context.Videos
            .AsNoTracking()  // Performance: Read-only query, no change tracking needed
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .AsQueryable();

        // Apply status filter if provided
        if (statusFilter.HasValue)
        {
            query = query.Where(v => v.Status == statusFilter.Value);
        }

        // Apply search filter (case-insensitive search across title, description, uploader)
        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var lowerQuery = searchQuery.ToLower();
            query = query.Where(v =>
                v.Title.ToLower().Contains(lowerQuery) ||
                (v.Description != null && v.Description.ToLower().Contains(lowerQuery)) ||
                (v.Uploader != null && v.Uploader.ToLower().Contains(lowerQuery)));
        }

        // Apply sorting
        query = ApplySorting(query, sortBy, descending);

        // Apply pagination
        return await query
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<int> GetTotalCountAsync(DownloadStatus? statusFilter = null)
    {
        // Use cache if available
        if (_cacheService != null)
        {
            var cacheKey = VideoCacheService.GetCountCacheKey(statusFilter);
            return await _cacheService.GetOrSetCountAsync(cacheKey, async () =>
            {
                var query = _context.Videos.AsQueryable();

                if (statusFilter.HasValue)
                {
                    query = query.Where(v => v.Status == statusFilter.Value);
                }

                return await query.CountAsync();
            });
        }

        // Fallback without cache
        var directQuery = _context.Videos.AsQueryable();

        if (statusFilter.HasValue)
        {
            directQuery = directQuery.Where(v => v.Status == statusFilter.Value);
        }

        return await directQuery.CountAsync();
    }

    public async Task<int> GetSearchCountAsync(string searchQuery, DownloadStatus? statusFilter = null)
    {
        // Use cache if available
        if (_cacheService != null && !string.IsNullOrWhiteSpace(searchQuery))
        {
            var cacheKey = VideoCacheService.GetSearchCountCacheKey(searchQuery, statusFilter);
            return await _cacheService.GetOrSetCountAsync(cacheKey, async () =>
            {
                var query = _context.Videos.AsQueryable();

                if (statusFilter.HasValue)
                {
                    query = query.Where(v => v.Status == statusFilter.Value);
                }

                if (!string.IsNullOrWhiteSpace(searchQuery))
                {
                    var lowerQuery = searchQuery.ToLower();
                    query = query.Where(v =>
                        v.Title.ToLower().Contains(lowerQuery) ||
                        (v.Description != null && v.Description.ToLower().Contains(lowerQuery)) ||
                        (v.Uploader != null && v.Uploader.ToLower().Contains(lowerQuery)));
                }

                return await query.CountAsync();
            });
        }

        // Fallback without cache
        var directQuery = _context.Videos.AsQueryable();

        if (statusFilter.HasValue)
        {
            directQuery = directQuery.Where(v => v.Status == statusFilter.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var lowerQuery = searchQuery.ToLower();
            directQuery = directQuery.Where(v =>
                v.Title.ToLower().Contains(lowerQuery) ||
                (v.Description != null && v.Description.ToLower().Contains(lowerQuery)) ||
                (v.Uploader != null && v.Uploader.ToLower().Contains(lowerQuery)));
        }

        return await directQuery.CountAsync();
    }

    public async Task<IEnumerable<Video>> GetByIdsAsync(IEnumerable<int> ids)
    {
        var idList = ids.ToList();
        if (!idList.Any())
        {
            return Enumerable.Empty<Video>();
        }

        return await _context.Videos
            .Where(v => idList.Contains(v.Id))
            .ToListAsync();
    }

    public async Task UpdateTagsAsync(int videoId, IEnumerable<int> tagIds)
    {
        var video = await _context.Videos
            .Include(v => v.Tags)
            .FirstOrDefaultAsync(v => v.Id == videoId);

        if (video == null)
        {
            throw new ArgumentException($"Video with ID {videoId} not found", nameof(videoId));
        }

        var tagIdList = tagIds.ToList();
        var tags = await _context.Tags
            .Where(t => tagIdList.Contains(t.Id))
            .ToListAsync();

        video.Tags.Clear();
        foreach (var tag in tags)
        {
            video.Tags.Add(tag);
        }

        await _context.SaveChangesAsync();

        // Invalidate cache for this video
        _cacheService?.Invalidate($"video_{videoId}");
    }

    public async Task<IEnumerable<Video>> GetFavoritesAsync(int skip, int take)
    {
        return await _context.Videos
            .AsNoTracking()
            .Include(v => v.Channel)
            .Include(v => v.Tags)
            .Where(v => v.IsFavorite)
            .OrderByDescending(v => v.FavoriteChangedAt.HasValue)
            .ThenByDescending(v => v.FavoriteChangedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<int> GetFavoritesCountAsync()
    {
        return await _context.Videos
            .Where(v => v.IsFavorite)
            .CountAsync();
    }

    public async Task ToggleFavoriteAsync(int videoId)
    {
        var video = await _context.Videos.FindAsync(videoId);
        if (video == null)
        {
            throw new InvalidOperationException($"Video with ID {videoId} not found");
        }

        video.IsFavorite = !video.IsFavorite;
        video.FavoriteChangedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _cacheService?.InvalidateGroup("videos");
        _cacheService?.InvalidateGroup("counts");
    }

    private IQueryable<Video> ApplySorting(IQueryable<Video> query, VideoSortBy sortBy, bool descending)
    {
        return sortBy switch
        {
            // Nullable DateTime - nulls last in ascending, first in descending
            VideoSortBy.DateDownloaded => descending
                ? query.OrderByDescending(v => v.DownloadedAt.HasValue).ThenByDescending(v => v.DownloadedAt)
                : query.OrderBy(v => v.DownloadedAt.HasValue).ThenBy(v => v.DownloadedAt),

            VideoSortBy.DateCreated => descending
                ? query.OrderByDescending(v => v.CreatedAt)
                : query.OrderBy(v => v.CreatedAt),

            VideoSortBy.Title => descending
                ? query.OrderByDescending(v => v.Title)
                : query.OrderBy(v => v.Title),

            // Nullable long - nulls last in ascending, first in descending
            VideoSortBy.FileSize => descending
                ? query.OrderByDescending(v => v.FileSizeBytes.HasValue).ThenByDescending(v => v.FileSizeBytes)
                : query.OrderBy(v => v.FileSizeBytes.HasValue).ThenBy(v => v.FileSizeBytes),

            // Nullable TimeSpan - nulls last in ascending, first in descending
            VideoSortBy.Duration => descending
                ? query.OrderByDescending(v => v.Duration.HasValue).ThenByDescending(v => v.Duration)
                : query.OrderBy(v => v.Duration.HasValue).ThenBy(v => v.Duration),

            // Nullable string - nulls last in ascending, first in descending
            VideoSortBy.Uploader => descending
                ? query.OrderByDescending(v => v.Uploader != null).ThenByDescending(v => v.Uploader)
                : query.OrderBy(v => v.Uploader != null).ThenBy(v => v.Uploader),

            VideoSortBy.HasThumbnail => descending
                ? query.OrderByDescending(v => v.ThumbnailUrl != null && v.ThumbnailUrl != "")
                      .ThenByDescending(v => v.DownloadedAt.HasValue).ThenByDescending(v => v.DownloadedAt)
                : query.OrderBy(v => v.ThumbnailUrl != null && v.ThumbnailUrl != "")
                      .ThenBy(v => v.DownloadedAt.HasValue).ThenBy(v => v.DownloadedAt),

            _ => descending
                ? query.OrderByDescending(v => v.DownloadedAt.HasValue).ThenByDescending(v => v.DownloadedAt)
                : query.OrderBy(v => v.DownloadedAt.HasValue).ThenBy(v => v.DownloadedAt)
        };
    }
}
