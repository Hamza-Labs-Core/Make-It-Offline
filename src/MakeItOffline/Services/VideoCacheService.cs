using System;
using System.Collections.Concurrent;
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
    private readonly ConcurrentDictionary<string, HashSet<string>> _cacheGroups = new();
    private const int DefaultCacheDurationMinutes = 5;
    
    public VideoCacheService(IMemoryCache? cache = null)
    {
        _cache = cache ?? new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = 1000  // Limit cache to 1000 entries
        });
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
        
        // Track in cache group for selective invalidation
        TrackCacheKey("counts", cacheKey);
        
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
        
        // Track in cache group for selective invalidation
        TrackCacheKey("videos", cacheKey);
        
        return videos;
    }
    
    /// <summary>
    /// Track cache key in a group for selective invalidation
    /// </summary>
    private void TrackCacheKey(string groupName, string cacheKey)
    {
        _cacheGroups.AddOrUpdate(
            groupName,
            _ => new HashSet<string> { cacheKey },
            (_, existing) =>
            {
                lock (existing)
                {
                    existing.Add(cacheKey);
                }
                return existing;
            });
    }
    
    /// <summary>
    /// Invalidate all cache entries in a specific group
    /// </summary>
    public void InvalidateGroup(string groupName)
    {
        if (_cacheGroups.TryRemove(groupName, out var keys))
        {
            lock (keys)
            {
                foreach (var key in keys)
                {
                    _cache.Remove(key);
                }
            }
        }
    }
    
    /// <summary>
    /// Invalidate cache entries matching a pattern (deprecated - use InvalidateGroup instead)
    /// </summary>
    [Obsolete("Use InvalidateGroup for selective invalidation")]
    public void InvalidatePattern(string pattern)
    {
        // Deprecated: Nuclear approach - clears everything
        // Use InvalidateGroup("videos") or InvalidateGroup("counts") instead
        ClearAll();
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
        _cacheGroups.Clear();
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
