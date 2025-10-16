using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for translation cache operations
/// </summary>
public class TranslationCacheRepository : ITranslationCacheRepository
{
    private readonly MakeItOfflineDbContext _context;
    private readonly ILogger<TranslationCacheRepository>? _logger;

    public TranslationCacheRepository(MakeItOfflineDbContext context, ILogger<TranslationCacheRepository>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<TranslationCache?> GetCachedTranslationAsync(
        string sourceTextHash,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cache = await _context.TranslationCache
                .FirstOrDefaultAsync(tc =>
                    tc.SourceTextHash == sourceTextHash &&
                    tc.SourceLanguage == sourceLanguage &&
                    tc.TargetLanguage == targetLanguage &&
                    tc.Provider == provider,
                    cancellationToken);

            if (cache != null)
            {
                _logger?.LogDebug("Cache hit for hash {Hash} ({Source} -> {Target})",
                    sourceTextHash.Substring(0, 8), sourceLanguage, targetLanguage);
            }

            return cache;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error retrieving cached translation");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TranslationCache> AddToCacheAsync(
        string sourceText,
        string translatedText,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var hash = ComputeTextHash(sourceText);

            // Check if already exists
            var existing = await GetCachedTranslationAsync(
                hash, sourceLanguage, targetLanguage, provider, cancellationToken);

            if (existing != null)
            {
                // Update existing entry
                existing.TranslatedText = translatedText;
                existing.RecordAccess();
                await _context.SaveChangesAsync(cancellationToken);
                return existing;
            }

            // Create new entry
            var cache = new TranslationCache
            {
                SourceLanguage = sourceLanguage,
                TargetLanguage = targetLanguage,
                SourceTextHash = hash,
                SourceText = sourceText,
                TranslatedText = translatedText,
                CharacterCount = sourceText.Length,
                Provider = provider,
                Metadata = metadata,
                CreatedAt = DateTime.UtcNow,
                LastAccessedAt = DateTime.UtcNow,
                AccessCount = 1
            };

            _context.TranslationCache.Add(cache);
            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogDebug("Added translation to cache: {CharCount} chars ({Source} -> {Target})",
                cache.CharacterCount, sourceLanguage, targetLanguage);

            return cache;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error adding translation to cache");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<Dictionary<string, TranslationCache>> GetCachedTranslationBatchAsync(
        IEnumerable<string> sourceTextHashes,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var hashList = sourceTextHashes.ToList();

            var cacheEntries = await _context.TranslationCache
                .Where(tc =>
                    hashList.Contains(tc.SourceTextHash) &&
                    tc.SourceLanguage == sourceLanguage &&
                    tc.TargetLanguage == targetLanguage &&
                    tc.Provider == provider)
                .ToListAsync(cancellationToken);

            var result = cacheEntries.ToDictionary(tc => tc.SourceTextHash);

            _logger?.LogDebug("Batch cache lookup: {Hit}/{Total} hits",
                result.Count, hashList.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error retrieving batch cached translations");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> AddToCacheBatchAsync(
        IEnumerable<(string SourceText, string TranslatedText, string SourceLanguage, string TargetLanguage, string Provider)> translations,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var translationList = translations.ToList();
            var added = 0;

            foreach (var translation in translationList)
            {
                var hash = ComputeTextHash(translation.SourceText);

                // Check if already exists
                var existing = await _context.TranslationCache
                    .FirstOrDefaultAsync(tc =>
                        tc.SourceTextHash == hash &&
                        tc.SourceLanguage == translation.SourceLanguage &&
                        tc.TargetLanguage == translation.TargetLanguage &&
                        tc.Provider == translation.Provider,
                        cancellationToken);

                if (existing != null)
                {
                    // Update existing
                    existing.TranslatedText = translation.TranslatedText;
                    existing.RecordAccess();
                }
                else
                {
                    // Add new
                    var cache = new TranslationCache
                    {
                        SourceLanguage = translation.SourceLanguage,
                        TargetLanguage = translation.TargetLanguage,
                        SourceTextHash = hash,
                        SourceText = translation.SourceText,
                        TranslatedText = translation.TranslatedText,
                        CharacterCount = translation.SourceText.Length,
                        Provider = translation.Provider,
                        CreatedAt = DateTime.UtcNow,
                        LastAccessedAt = DateTime.UtcNow,
                        AccessCount = 1
                    };

                    _context.TranslationCache.Add(cache);
                    added++;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogDebug("Added {Count} translations to cache", added);
            return added;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error adding batch translations to cache");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task UpdateAccessAsync(int cacheId, CancellationToken cancellationToken = default)
    {
        try
        {
            var cache = await _context.TranslationCache.FindAsync(new object[] { cacheId }, cancellationToken);
            if (cache != null)
            {
                cache.RecordAccess();
                await _context.SaveChangesAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error updating cache access for ID {Id}", cacheId);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task UpdateAccessBatchAsync(IEnumerable<int> cacheIds, CancellationToken cancellationToken = default)
    {
        try
        {
            var idList = cacheIds.ToList();
            var entries = await _context.TranslationCache
                .Where(tc => idList.Contains(tc.Id))
                .ToListAsync(cancellationToken);

            foreach (var entry in entries)
            {
                entry.RecordAccess();
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogDebug("Updated access for {Count} cache entries", entries.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error updating batch cache access");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> CleanupOldEntriesAsync(DateTime olderThan, CancellationToken cancellationToken = default)
    {
        try
        {
            var entriesToDelete = await _context.TranslationCache
                .Where(tc => tc.CreatedAt < olderThan)
                .ToListAsync(cancellationToken);

            _context.TranslationCache.RemoveRange(entriesToDelete);
            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogInformation("Cleaned up {Count} old cache entries", entriesToDelete.Count);
            return entriesToDelete.Count;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error cleaning up old cache entries");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> CleanupBySizeAsync(long maxSizeBytes, int minAccessCount = 1, CancellationToken cancellationToken = default)
    {
        try
        {
            // Calculate current cache size
            var allEntries = await _context.TranslationCache
                .OrderBy(tc => tc.LastAccessedAt) // LRU order
                .ToListAsync(cancellationToken);

            long currentSize = allEntries.Sum(e => (long)(e.SourceText.Length + e.TranslatedText.Length) * 2); // Approximate size in bytes
            var toDelete = new List<TranslationCache>();

            // Remove least recently used entries until under size limit
            foreach (var entry in allEntries)
            {
                if (currentSize <= maxSizeBytes)
                    break;

                // Skip frequently accessed entries
                if (entry.AccessCount >= minAccessCount)
                    continue;

                toDelete.Add(entry);
                currentSize -= (entry.SourceText.Length + entry.TranslatedText.Length) * 2;
            }

            if (toDelete.Any())
            {
                _context.TranslationCache.RemoveRange(toDelete);
                await _context.SaveChangesAsync(cancellationToken);
            }

            _logger?.LogInformation("Cleaned up {Count} cache entries for size limit", toDelete.Count);
            return toDelete.Count;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error cleaning up cache by size");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<CacheStatistics> GetCacheStatsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var stats = new CacheStatistics();

            if (!await _context.TranslationCache.AnyAsync(cancellationToken))
                return stats;

            stats.TotalEntries = await _context.TranslationCache.CountAsync(cancellationToken);
            stats.TotalCharactersCached = await _context.TranslationCache.SumAsync(tc => (long)tc.CharacterCount, cancellationToken);
            stats.TotalCacheHits = await _context.TranslationCache.SumAsync(tc => (long)tc.AccessCount, cancellationToken);
            stats.AverageAccessCount = await _context.TranslationCache.AverageAsync(tc => tc.AccessCount, cancellationToken);

            var allEntries = await _context.TranslationCache
                .Select(tc => new { tc.SourceText, tc.TranslatedText, tc.CreatedAt })
                .ToListAsync(cancellationToken);

            stats.TotalSizeBytes = allEntries.Sum(e => (long)(e.SourceText.Length + e.TranslatedText.Length) * 2);

            stats.OldestEntry = await _context.TranslationCache.MinAsync(tc => tc.CreatedAt, cancellationToken);
            stats.NewestEntry = await _context.TranslationCache.MaxAsync(tc => tc.CreatedAt, cancellationToken);

            // Get unique language pairs
            var languagePairs = await _context.TranslationCache
                .Select(tc => new { tc.SourceLanguage, tc.TargetLanguage })
                .Distinct()
                .ToListAsync(cancellationToken);

            stats.UniqueLanguagePairs = languagePairs.Count;

            // Most common languages
            var sourceLangs = await _context.TranslationCache
                .GroupBy(tc => tc.SourceLanguage)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefaultAsync(cancellationToken);

            stats.MostCommonSourceLanguage = sourceLangs;

            var targetLangs = await _context.TranslationCache
                .GroupBy(tc => tc.TargetLanguage)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefaultAsync(cancellationToken);

            stats.MostCommonTargetLanguage = targetLangs;

            // Estimate savings (assuming $20 per million characters)
            stats.EstimatedSavings = (stats.TotalCharactersCached / 1000000m) * 20m;

            return stats;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting cache statistics");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<CacheStatistics> GetCacheStatsByLanguageAsync(
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.TranslationCache
                .Where(tc => tc.SourceLanguage == sourceLanguage && tc.TargetLanguage == targetLanguage);

            var stats = new CacheStatistics();

            if (!await query.AnyAsync(cancellationToken))
                return stats;

            stats.TotalEntries = await query.CountAsync(cancellationToken);
            stats.TotalCharactersCached = await query.SumAsync(tc => (long)tc.CharacterCount, cancellationToken);
            stats.TotalCacheHits = await query.SumAsync(tc => (long)tc.AccessCount, cancellationToken);
            stats.AverageAccessCount = await query.AverageAsync(tc => tc.AccessCount, cancellationToken);

            var entries = await query
                .Select(tc => new { tc.SourceText, tc.TranslatedText, tc.CreatedAt })
                .ToListAsync(cancellationToken);

            stats.TotalSizeBytes = entries.Sum(e => (long)(e.SourceText.Length + e.TranslatedText.Length) * 2);

            stats.OldestEntry = await query.MinAsync(tc => tc.CreatedAt, cancellationToken);
            stats.NewestEntry = await query.MaxAsync(tc => tc.CreatedAt, cancellationToken);

            stats.MostCommonSourceLanguage = sourceLanguage;
            stats.MostCommonTargetLanguage = targetLanguage;
            stats.UniqueLanguagePairs = 1;

            stats.EstimatedSavings = (stats.TotalCharactersCached / 1000000m) * 20m;

            return stats;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting cache statistics for language pair");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<IList<TranslationCache>> SearchCacheAsync(
        string searchText,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.TranslationCache
                .Where(tc => tc.SourceText.Contains(searchText) || tc.TranslatedText.Contains(searchText))
                .OrderByDescending(tc => tc.AccessCount)
                .Take(limit);

            return await query.ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error searching cache");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<IList<TranslationCache>> GetMostUsedEntriesAsync(
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.TranslationCache
                .OrderByDescending(tc => tc.AccessCount)
                .ThenByDescending(tc => tc.LastAccessedAt)
                .Take(limit)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting most used cache entries");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<IList<TranslationCache>> GetRecentlyUsedEntriesAsync(
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.TranslationCache
                .OrderByDescending(tc => tc.LastAccessedAt)
                .Take(limit)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting recently used cache entries");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteCacheEntryAsync(int cacheId, CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = await _context.TranslationCache.FindAsync(new object[] { cacheId }, cancellationToken);
            if (entry == null)
                return false;

            _context.TranslationCache.Remove(entry);
            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogDebug("Deleted cache entry {Id}", cacheId);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error deleting cache entry {Id}", cacheId);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> DeleteByLanguagePairAsync(
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entries = await _context.TranslationCache
                .Where(tc => tc.SourceLanguage == sourceLanguage && tc.TargetLanguage == targetLanguage)
                .ToListAsync(cancellationToken);

            _context.TranslationCache.RemoveRange(entries);
            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogInformation("Deleted {Count} cache entries for {Source} -> {Target}",
                entries.Count, sourceLanguage, targetLanguage);

            return entries.Count;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error deleting cache by language pair");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> ClearCacheAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await _context.TranslationCache.CountAsync(cancellationToken);
            _context.TranslationCache.RemoveRange(_context.TranslationCache);
            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogWarning("Cleared entire cache ({Count} entries)", count);
            return count;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error clearing cache");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> ExportCacheAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            var entries = await _context.TranslationCache.ToListAsync(cancellationToken);

            var exportData = entries.Select(e => new
            {
                e.SourceLanguage,
                e.TargetLanguage,
                e.SourceText,
                e.TranslatedText,
                e.Provider,
                e.CreatedAt,
                e.AccessCount
            });

            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            await File.WriteAllTextAsync(filePath, json, cancellationToken);

            _logger?.LogInformation("Exported {Count} cache entries to {Path}", entries.Count, filePath);
            return entries.Count;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error exporting cache to {Path}", filePath);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> ImportCacheAsync(string filePath, bool overwriteExisting = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await File.ReadAllTextAsync(filePath, cancellationToken);
            var entries = JsonSerializer.Deserialize<List<ImportEntry>>(json);

            if (entries == null || !entries.Any())
                return 0;

            var imported = 0;

            foreach (var entry in entries)
            {
                var hash = ComputeTextHash(entry.SourceText);
                var existing = await GetCachedTranslationAsync(
                    hash, entry.SourceLanguage, entry.TargetLanguage, entry.Provider, cancellationToken);

                if (existing != null && !overwriteExisting)
                    continue;

                if (existing != null)
                {
                    existing.TranslatedText = entry.TranslatedText;
                    existing.AccessCount = entry.AccessCount;
                }
                else
                {
                    _context.TranslationCache.Add(new TranslationCache
                    {
                        SourceLanguage = entry.SourceLanguage,
                        TargetLanguage = entry.TargetLanguage,
                        SourceTextHash = hash,
                        SourceText = entry.SourceText,
                        TranslatedText = entry.TranslatedText,
                        CharacterCount = entry.SourceText.Length,
                        Provider = entry.Provider,
                        CreatedAt = entry.CreatedAt,
                        LastAccessedAt = DateTime.UtcNow,
                        AccessCount = entry.AccessCount
                    });
                    imported++;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger?.LogInformation("Imported {Count} cache entries from {Path}", imported, filePath);
            return imported;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error importing cache from {Path}", filePath);
            throw;
        }
    }

    /// <inheritdoc/>
    public string ComputeTextHash(string text)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(text.Normalize());
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private class ImportEntry
    {
        public string SourceLanguage { get; set; } = string.Empty;
        public string TargetLanguage { get; set; } = string.Empty;
        public string SourceText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string Provider { get; set; } = "DeepL";
        public DateTime CreatedAt { get; set; }
        public int AccessCount { get; set; }
    }
}