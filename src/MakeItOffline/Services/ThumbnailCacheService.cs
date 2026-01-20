using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media.Imaging;
using MakeItOffline.Avalonia.Logging;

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
    private readonly ILoggerService _logger;
    private bool _disposed = false;

    public ThumbnailCacheService(int maxCacheSize = 200)
    {
        _maxCacheSize = maxCacheSize;
        _logger = LoggerService.ForContext<ThumbnailCacheService>();
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.ServiceInitialized,
            new { Service = "ThumbnailCacheService", MaxCacheSize = maxCacheSize });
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
            _logger.LogDebug("Event: {Event}, Data: {@Data}", LogEvents.CacheHit,
                new { Key = url.GetHashCode(), CacheSize = _cache.Count });
            return entry.Bitmap;
        }

        _logger.LogDebug("Event: {Event}, Data: {@Data}", LogEvents.CacheMiss,
            new { Key = url.GetHashCode(), CacheSize = _cache.Count });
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
                _logger.LogDebug("Event: {Event}, Data: {@Data}", LogEvents.CacheEviction,
                    new { Reason = "CacheFull", CacheSize = _cache.Count, MaxSize = _maxCacheSize });
                EvictOldest();
            }

            _cache[url] = new CacheEntry
            {
                Bitmap = bitmap,
                LastAccessed = DateTime.UtcNow
            };

            _logger.LogDebug("Event: {Event}, Data: {@Data}", "CacheSet",
                new { Key = url.GetHashCode(), CacheSize = _cache.Count });
        }
    }

    /// <summary>
    /// Remove thumbnail from cache
    /// </summary>
    public void Remove(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        if (_cache.TryRemove(url, out _))
        {
            _logger.LogDebug("Event: {Event}, Data: {@Data}", "CacheRemove",
                new { Key = url.GetHashCode(), CacheSize = _cache.Count });
        }
    }

    /// <summary>
    /// Clear all cached thumbnails
    /// </summary>
    public void Clear()
    {
        var previousCount = _cache.Count;
        foreach (var entry in _cache.Values)
        {
            entry.Bitmap?.Dispose();
        }
        _cache.Clear();
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.CacheCleared,
            new { ClearedCount = previousCount });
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
                _logger.LogDebug("Event: {Event}, Data: {@Data}", LogEvents.CacheEviction,
                    new { Key = oldestEntry.Key.GetHashCode(), CacheSize = _cache.Count });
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
            _logger.LogInformation("Event: {Event}, Data: {@Data}", "CacheDisposed",
                new { CachedItemCount = _cache.Count });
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
