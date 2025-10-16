using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for translation cache operations
/// </summary>
public interface ITranslationCacheRepository
{
    /// <summary>
    /// Get a cached translation by hash and language pair
    /// </summary>
    /// <param name="sourceTextHash">SHA-256 hash of source text</param>
    /// <param name="sourceLanguage">Source language code</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="provider">Translation provider name</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cached translation entry or null if not found</returns>
    Task<TranslationCache?> GetCachedTranslationAsync(
        string sourceTextHash,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Add a new translation to the cache
    /// </summary>
    /// <param name="sourceText">Original text</param>
    /// <param name="translatedText">Translated text</param>
    /// <param name="sourceLanguage">Source language code</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="provider">Translation provider name</param>
    /// <param name="metadata">Optional metadata JSON</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created cache entry</returns>
    Task<TranslationCache> AddToCacheAsync(
        string sourceText,
        string translatedText,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        string? metadata = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get multiple cached translations in batch
    /// </summary>
    /// <param name="sourceTextHashes">Collection of source text hashes</param>
    /// <param name="sourceLanguage">Source language code</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="provider">Translation provider name</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Dictionary of hash to cache entry</returns>
    Task<Dictionary<string, TranslationCache>> GetCachedTranslationBatchAsync(
        IEnumerable<string> sourceTextHashes,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Add multiple translations to cache in batch
    /// </summary>
    /// <param name="translations">Collection of translations to cache</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries added</returns>
    Task<int> AddToCacheBatchAsync(
        IEnumerable<(string SourceText, string TranslatedText, string SourceLanguage, string TargetLanguage, string Provider)> translations,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update access tracking for a cache entry
    /// </summary>
    /// <param name="cacheId">Cache entry ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task UpdateAccessAsync(int cacheId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update access tracking for multiple cache entries
    /// </summary>
    /// <param name="cacheIds">Collection of cache entry IDs</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task UpdateAccessBatchAsync(IEnumerable<int> cacheIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clean up old cache entries based on age
    /// </summary>
    /// <param name="olderThan">Remove entries older than this date</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries removed</returns>
    Task<int> CleanupOldEntriesAsync(DateTime olderThan, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clean up cache entries using LRU eviction to stay under size limit
    /// </summary>
    /// <param name="maxSizeBytes">Maximum cache size in bytes</param>
    /// <param name="minAccessCount">Minimum access count to preserve</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries removed</returns>
    Task<int> CleanupBySizeAsync(long maxSizeBytes, int minAccessCount = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get cache statistics
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cache statistics</returns>
    Task<CacheStatistics> GetCacheStatsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get cache statistics for a specific language pair
    /// </summary>
    /// <param name="sourceLanguage">Source language code</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cache statistics for language pair</returns>
    Task<CacheStatistics> GetCacheStatsByLanguageAsync(
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Search cache entries by text content
    /// </summary>
    /// <param name="searchText">Text to search for</param>
    /// <param name="limit">Maximum results to return</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Matching cache entries</returns>
    Task<IList<TranslationCache>> SearchCacheAsync(
        string searchText,
        int limit = 100,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get most frequently used cache entries
    /// </summary>
    /// <param name="limit">Number of entries to return</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Most frequently accessed cache entries</returns>
    Task<IList<TranslationCache>> GetMostUsedEntriesAsync(
        int limit = 100,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get recently used cache entries
    /// </summary>
    /// <param name="limit">Number of entries to return</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Recently accessed cache entries</returns>
    Task<IList<TranslationCache>> GetRecentlyUsedEntriesAsync(
        int limit = 100,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete specific cache entry
    /// </summary>
    /// <param name="cacheId">Cache entry ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if deleted, false if not found</returns>
    Task<bool> DeleteCacheEntryAsync(int cacheId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete all cache entries for a language pair
    /// </summary>
    /// <param name="sourceLanguage">Source language code</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries deleted</returns>
    Task<int> DeleteByLanguagePairAsync(
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Clear entire cache
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries cleared</returns>
    Task<int> ClearCacheAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Export cache to file for backup
    /// </summary>
    /// <param name="filePath">Path to export file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries exported</returns>
    Task<int> ExportCacheAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Import cache from backup file
    /// </summary>
    /// <param name="filePath">Path to import file</param>
    /// <param name="overwriteExisting">Whether to overwrite existing entries</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries imported</returns>
    Task<int> ImportCacheAsync(string filePath, bool overwriteExisting = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compute SHA-256 hash for text
    /// </summary>
    /// <param name="text">Text to hash</param>
    /// <returns>SHA-256 hash as hex string</returns>
    string ComputeTextHash(string text);
}

/// <summary>
/// Cache statistics model
/// </summary>
public class CacheStatistics
{
    /// <summary>
    /// Total number of cache entries
    /// </summary>
    public int TotalEntries { get; set; }

    /// <summary>
    /// Total size of cache in bytes
    /// </summary>
    public long TotalSizeBytes { get; set; }

    /// <summary>
    /// Total character count cached
    /// </summary>
    public long TotalCharactersCached { get; set; }

    /// <summary>
    /// Total number of cache hits
    /// </summary>
    public long TotalCacheHits { get; set; }

    /// <summary>
    /// Average access count per entry
    /// </summary>
    public double AverageAccessCount { get; set; }

    /// <summary>
    /// Number of unique language pairs
    /// </summary>
    public int UniqueLanguagePairs { get; set; }

    /// <summary>
    /// Oldest cache entry date
    /// </summary>
    public DateTime? OldestEntry { get; set; }

    /// <summary>
    /// Newest cache entry date
    /// </summary>
    public DateTime? NewestEntry { get; set; }

    /// <summary>
    /// Most common source language
    /// </summary>
    public string? MostCommonSourceLanguage { get; set; }

    /// <summary>
    /// Most common target language
    /// </summary>
    public string? MostCommonTargetLanguage { get; set; }

    /// <summary>
    /// Estimated cost savings in USD
    /// </summary>
    public decimal EstimatedSavings { get; set; }

    /// <summary>
    /// Get formatted size string
    /// </summary>
    public string GetFormattedSize()
    {
        if (TotalSizeBytes == 0) return "0 B";

        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = TotalSizeBytes;
        int order = 0;

        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }

    /// <summary>
    /// Calculate cache efficiency percentage
    /// </summary>
    public double GetCacheEfficiency()
    {
        if (TotalEntries == 0) return 0;
        return (double)TotalCacheHits / TotalEntries * 100;
    }
}