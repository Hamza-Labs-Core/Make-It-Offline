using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media.Imaging;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for caching video thumbnails to improve UI performance
/// Implements LRU (Least Recently Used) eviction policy
/// </summary>
public class ThumbnailCacheService : IDisposable
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
    private readonly int _maxCacheSize;
    private readonly object _lock = new();
    private bool _disposed = false;

    public ThumbnailCacheService(int maxCacheSize = 200)
    {
        _maxCacheSize = maxCacheSize;
    }

    private class CacheEntry
    {
        public Bitmap? Bitmap { get; set; }
        public DateTime LastAccessed { get; set; }
    }

    /// <summary>
    /// Get thumbnail from cache
    /// </summary>
    public Bitmap? Get(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        if (_cache.TryGetValue(url, out var entry))
        {
            entry.LastAccessed = DateTime.UtcNow;
            return entry.Bitmap;
        }

        return null;
    }

    /// <summary>
    /// Add thumbnail to cache
    /// </summary>
    public void Set(string url, Bitmap? bitmap)
    {
        if (string.IsNullOrWhiteSpace(url) || bitmap == null)
            return;

        lock (_lock)
        {
            // Evict oldest entries if cache is full
            if (_cache.Count >= _maxCacheSize)
            {
                EvictOldest();
            }

            _cache[url] = new CacheEntry
            {
                Bitmap = bitmap,
                LastAccessed = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Remove thumbnail from cache
    /// </summary>
    public void Remove(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        _cache.TryRemove(url, out _);
    }

    /// <summary>
    /// Clear all cached thumbnails
    /// </summary>
    public void Clear()
    {
        foreach (var entry in _cache.Values)
        {
            entry.Bitmap?.Dispose();
        }
        _cache.Clear();
    }

    /// <summary>
    /// Get cache statistics
    /// </summary>
    public CacheStatistics GetStatistics()
    {
        return new CacheStatistics
        {
            CachedItemCount = _cache.Count,
            MaxCacheSize = _maxCacheSize,
            UsagePercentage = (_cache.Count / (double)_maxCacheSize) * 100
        };
    }

    /// <summary>
    /// Evict the least recently used item
    /// </summary>
    private void EvictOldest()
    {
        var oldestEntry = _cache
            .OrderBy(kvp => kvp.Value.LastAccessed)
            .FirstOrDefault();

        if (oldestEntry.Key != null)
        {
            if (_cache.TryRemove(oldestEntry.Key, out var removed))
            {
                removed.Bitmap?.Dispose();
            }
        }
    }

    public class CacheStatistics
    {
        public int CachedItemCount { get; set; }
        public int MaxCacheSize { get; set; }
        public double UsagePercentage { get; set; }
    }
    
    /// <summary>
    /// Dispose of all cached bitmaps
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            Clear();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
    
    /// <summary>
    /// Finalizer to ensure resources are cleaned up
    /// </summary>
    ~ThumbnailCacheService()
    {
        Dispose();
    }
}
