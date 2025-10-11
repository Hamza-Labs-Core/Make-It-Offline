using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Data.Repositories;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for caching video query results to improve performance with large datasets
/// </summary>
public class VideoCacheService
{
    private readonly IMemoryCache _cache;
    private const int DefaultCacheDurationMinutes = 5;
    
    public VideoCacheService()
    {
        _cache = new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = 1000  // Limit cache to 1000 entries
        });
    }
    
    public VideoCacheService(IMemoryCache cache)
    {
        _cache = cache;
    }
    
    /// <summary>
    /// Get cached count or compute and cache it
    /// </summary>
    public async Task<int> GetOrSetCountAsync(
        string cacheKey,
        Func<Task<int>> computeFunc,
        TimeSpan? expiration = null)
    {
        if (_cache.TryGetValue(cacheKey, out int cachedCount))
        {
            return cachedCount;
        }
        
        var count = await computeFunc();
        
        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(DefaultCacheDurationMinutes),
            Size = 1
        };
        
        _cache.Set(cacheKey, count, cacheOptions);
        return count;
    }
    
    /// <summary>
    /// Get cached video list or compute and cache it
    /// </summary>
    public async Task<IEnumerable<Video>> GetOrSetVideosAsync(
        string cacheKey,
        Func<Task<IEnumerable<Video>>> computeFunc,
        TimeSpan? expiration = null)
    {
        if (_cache.TryGetValue(cacheKey, out IEnumerable<Video>? cachedVideos) && cachedVideos != null)
        {
            return cachedVideos;
        }
        
        var videos = await computeFunc();
        
        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(DefaultCacheDurationMinutes),
            Size = 1
        };
        
        _cache.Set(cacheKey, videos, cacheOptions);
        return videos;
    }
    
    /// <summary>
    /// Invalidate cache entries matching a pattern
    /// </summary>
    public void InvalidatePattern(string pattern)
    {
        // Note: MemoryCache doesn't support pattern-based invalidation
        // For production, consider using a more advanced cache like Redis
        // For now, we'll clear the entire cache when videos change
        if (_cache is MemoryCache memoryCache)
        {
            memoryCache.Compact(1.0);  // Remove all entries
        }
    }
    
    /// <summary>
    /// Invalidate specific cache key
    /// </summary>
    public void Invalidate(string cacheKey)
    {
        _cache.Remove(cacheKey);
    }
    
    /// <summary>
    /// Clear all cache entries
    /// </summary>
    public void ClearAll()
    {
        if (_cache is MemoryCache memoryCache)
        {
            memoryCache.Compact(1.0);
        }
    }
    
    /// <summary>
    /// Generate cache key for count queries
    /// </summary>
    public static string GetCountCacheKey(DownloadStatus? statusFilter = null)
    {
        return $"count_{statusFilter?.ToString() ?? "all"}";
    }
    
    /// <summary>
    /// Generate cache key for search count queries
    /// </summary>
    public static string GetSearchCountCacheKey(string searchQuery, DownloadStatus? statusFilter = null)
    {
        return $"searchcount_{searchQuery}_{statusFilter?.ToString() ?? "all"}";
    }
    
    /// <summary>
    /// Generate cache key for paged queries
    /// </summary>
    public static string GetPagedCacheKey(
        int skip,
        int take,
        VideoSortBy sortBy,
        bool descending,
        DownloadStatus? statusFilter = null)
    {
        return $"paged_{skip}_{take}_{sortBy}_{descending}_{statusFilter?.ToString() ?? "all"}";
    }
    
    /// <summary>
    /// Generate cache key for search queries
    /// </summary>
    public static string GetSearchCacheKey(
        string searchQuery,
        int skip,
        int take,
        VideoSortBy sortBy,
        bool descending,
        DownloadStatus? statusFilter = null)
    {
        return $"search_{searchQuery}_{skip}_{take}_{sortBy}_{descending}_{statusFilter?.ToString() ?? "all"}";
    }
}
