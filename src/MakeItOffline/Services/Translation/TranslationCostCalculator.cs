using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services.Translation;

/// <summary>
/// Service for calculating translation costs and estimating usage
/// </summary>
public class TranslationCostCalculator
{
    private readonly ITranslationCacheRepository _cacheRepository;
    private readonly TranslationLimitSettings _limitSettings;
    private readonly ILogger<TranslationCostCalculator>? _logger;

    // DeepL pricing constants (USD per million characters)
    private const decimal FreeCharacterLimit = 500_000;
    private const decimal ProCostPerMillion = 20.00m;
    private const decimal ProPlusCostPerMillion = 8.00m; // Volume discount

    public TranslationCostCalculator(
        ITranslationCacheRepository cacheRepository,
        IOptions<TranslationLimitSettings> limitSettings,
        ILogger<TranslationCostCalculator>? logger = null)
    {
        _cacheRepository = cacheRepository;
        _limitSettings = limitSettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Estimate translation cost for a subtitle document
    /// </summary>
    public async Task<TranslationCostEstimate> EstimateCostAsync(
        SubtitleDocument document,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL",
        CancellationToken cancellationToken = default)
    {
        if (document == null || !document.Entries.Any())
        {
            return new TranslationCostEstimate();
        }

        var estimate = new TranslationCostEstimate
        {
            Provider = provider,
            SourceLanguage = sourceLanguage,
            TargetLanguage = targetLanguage
        };

        // Calculate unique texts and their character counts
        var textMap = new Dictionary<string, SubtitleTextInfo>();
        var duplicateCount = 0;

        foreach (var entry in document.Entries)
        {
            if (string.IsNullOrWhiteSpace(entry.Text))
                continue;

            var normalizedText = entry.Text.Trim();
            var hash = ComputeTextHash(normalizedText);

            if (textMap.ContainsKey(hash))
            {
                textMap[hash].OccurrenceCount++;
                duplicateCount++;
            }
            else
            {
                textMap[hash] = new SubtitleTextInfo
                {
                    Text = normalizedText,
                    Hash = hash,
                    CharacterCount = normalizedText.Length,
                    OccurrenceCount = 1
                };
            }
        }

        estimate.TotalEntries = document.Entries.Count;
        estimate.UniqueTexts = textMap.Count;
        estimate.DuplicateTexts = duplicateCount;

        // Get cached translations
        var hashes = textMap.Keys.ToList();
        var cachedTranslations = await _cacheRepository.GetCachedTranslationBatchAsync(
            hashes, sourceLanguage, targetLanguage, provider, cancellationToken);

        // Calculate character counts
        foreach (var textInfo in textMap.Values)
        {
            var totalCharsForText = textInfo.CharacterCount * textInfo.OccurrenceCount;
            estimate.TotalCharacters += totalCharsForText;

            if (cachedTranslations.ContainsKey(textInfo.Hash))
            {
                estimate.CachedCharacters += totalCharsForText;
                estimate.CachedTexts++;
            }
            else
            {
                // Only count unique text once for billing (deduplication)
                estimate.BillableCharacters += textInfo.CharacterCount;
                estimate.NewTexts++;
            }
        }

        // Calculate cache savings from deduplication
        var deduplicationSavings = 0;
        foreach (var textInfo in textMap.Values.Where(t => t.OccurrenceCount > 1))
        {
            // We only translate once but use multiple times
            deduplicationSavings += textInfo.CharacterCount * (textInfo.OccurrenceCount - 1);
        }
        estimate.DeduplicationSavings = deduplicationSavings;

        // Calculate costs
        estimate.EstimatedCost = CalculateCost(estimate.BillableCharacters);
        estimate.CostWithoutCache = CalculateCost(estimate.TotalCharacters);
        estimate.CacheSavings = estimate.CostWithoutCache - estimate.EstimatedCost;

        // Calculate efficiency metrics
        if (estimate.TotalCharacters > 0)
        {
            estimate.CacheHitRate = (double)estimate.CachedCharacters / estimate.TotalCharacters * 100;
            estimate.CompressionRatio = (double)estimate.BillableCharacters / estimate.TotalCharacters * 100;
        }

        // Check limits and warnings
        if (estimate.BillableCharacters > _limitSettings.CharacterWarningThreshold)
        {
            estimate.Warnings.Add($"Translation will use {estimate.BillableCharacters:N0} characters, exceeding warning threshold of {_limitSettings.CharacterWarningThreshold:N0}");
        }

        if (estimate.EstimatedCost > _limitSettings.MaxCostWarningThreshold)
        {
            estimate.Warnings.Add($"Estimated cost ${estimate.EstimatedCost:F2} exceeds warning threshold of ${_limitSettings.MaxCostWarningThreshold:F2}");
        }

        if (estimate.TotalEntries > _limitSettings.MaxEntriesPerFile)
        {
            estimate.Warnings.Add($"Subtitle has {estimate.TotalEntries} entries, exceeding limit of {_limitSettings.MaxEntriesPerFile}");
        }

        // Add recommendations
        if (estimate.CacheHitRate < 50 && estimate.TotalCharacters > 10000)
        {
            estimate.Recommendations.Add("Consider building up cache with smaller translations first");
        }

        if (estimate.DuplicateTexts > estimate.UniqueTexts * 0.3)
        {
            estimate.Recommendations.Add($"High duplication detected ({estimate.DuplicateTexts} duplicates) - deduplication will save {deduplicationSavings:N0} characters");
        }

        _logger?.LogInformation(
            "Translation cost estimate: {BillableChars:N0} billable chars (${Cost:F2}), " +
            "{CachedChars:N0} cached ({CacheHit:F1}%), {Duplicates} duplicates",
            estimate.BillableCharacters, estimate.EstimatedCost,
            estimate.CachedCharacters, estimate.CacheHitRate, estimate.DuplicateTexts);

        return estimate;
    }

    /// <summary>
    /// Calculate monthly usage statistics
    /// </summary>
    public async Task<MonthlyUsageStatistics> GetMonthlyUsageAsync(
        DateTime? month = null,
        CancellationToken cancellationToken = default)
    {
        var targetMonth = month ?? DateTime.UtcNow;
        var startDate = new DateTime(targetMonth.Year, targetMonth.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var endDate = startDate.AddMonths(1);

        var stats = new MonthlyUsageStatistics
        {
            Month = startDate,
            MonthlyLimit = _limitSettings.MonthlyCharacterLimit
        };

        // Get cache statistics for the month
        var cacheStats = await _cacheRepository.GetCacheStatsAsync(cancellationToken);

        // Calculate characters used (this would come from translation history in production)
        // For now, we'll estimate based on cache access
        var recentEntries = await _cacheRepository.GetRecentlyUsedEntriesAsync(1000, cancellationToken);
        var monthlyEntries = recentEntries.Where(e =>
            e.LastAccessedAt >= startDate && e.LastAccessedAt < endDate).ToList();

        stats.CharactersTranslated = monthlyEntries.Sum(e => e.CharacterCount * e.AccessCount);
        stats.CharactersCached = monthlyEntries.Sum(e => e.CharacterCount * (e.AccessCount - 1));
        stats.CharactersBilled = stats.CharactersTranslated - stats.CharactersCached;

        // Calculate costs
        stats.EstimatedCost = CalculateCost(stats.CharactersBilled);
        stats.SavedByCaching = CalculateCost(stats.CharactersCached);

        // Calculate remaining quota
        if (_limitSettings.MonthlyCharacterLimit > 0)
        {
            stats.CharactersRemaining = Math.Max(0,
                _limitSettings.MonthlyCharacterLimit - stats.CharactersBilled);
            stats.QuotaUsedPercentage = Math.Min(100,
                (double)stats.CharactersBilled / _limitSettings.MonthlyCharacterLimit * 100);
        }
        else
        {
            stats.CharactersRemaining = long.MaxValue;
            stats.QuotaUsedPercentage = 0;
        }

        // Daily average
        var daysInMonth = DateTime.DaysInMonth(startDate.Year, startDate.Month);
        var daysPassed = (DateTime.UtcNow - startDate).Days + 1;
        if (daysPassed > 0 && daysPassed <= daysInMonth)
        {
            stats.DailyAverage = stats.CharactersBilled / daysPassed;
            stats.ProjectedMonthlyUsage = stats.DailyAverage * daysInMonth;
        }

        return stats;
    }

    /// <summary>
    /// Calculate cost for character count
    /// </summary>
    public decimal CalculateCost(long characterCount)
    {
        if (characterCount <= 0)
            return 0;

        // Free tier
        if (characterCount <= FreeCharacterLimit)
            return 0;

        // Calculate billable characters (after free tier)
        var billableCharacters = characterCount - FreeCharacterLimit;

        // Use configured cost or default DeepL pricing
        var costPerMillion = _limitSettings.CostPerMillionCharacters > 0
            ? _limitSettings.CostPerMillionCharacters
            : ProCostPerMillion;

        // Apply volume discount for large translations
        if (billableCharacters > 10_000_000) // 10M+ characters
        {
            costPerMillion = ProPlusCostPerMillion;
        }

        return (billableCharacters / 1_000_000m) * costPerMillion;
    }

    /// <summary>
    /// Validate translation against limits
    /// </summary>
    public TranslationLimitValidation ValidateLimits(TranslationCostEstimate estimate)
    {
        var validation = new TranslationLimitValidation { IsValid = true };

        // Check character limit
        if (_limitSettings.MonthlyCharacterLimit > 0)
        {
            if (estimate.BillableCharacters > _limitSettings.MonthlyCharacterLimit)
            {
                validation.IsValid = false;
                validation.Errors.Add($"Translation requires {estimate.BillableCharacters:N0} characters, exceeding monthly limit of {_limitSettings.MonthlyCharacterLimit:N0}");
            }
        }

        // Check cost limit
        if (_limitSettings.MaxCostWarningThreshold > 0)
        {
            if (estimate.EstimatedCost > _limitSettings.MaxCostWarningThreshold)
            {
                validation.Warnings.Add($"Estimated cost ${estimate.EstimatedCost:F2} exceeds threshold of ${_limitSettings.MaxCostWarningThreshold:F2}");
            }
        }

        // Check file size (approximate)
        var estimatedFileSize = estimate.TotalCharacters * 2; // Rough estimate in bytes
        if (estimatedFileSize > _limitSettings.MaxFileSize)
        {
            validation.Warnings.Add($"Large subtitle file may take longer to process");
        }

        // Check entry count
        if (estimate.TotalEntries > _limitSettings.MaxEntriesPerFile)
        {
            validation.IsValid = false;
            validation.Errors.Add($"Subtitle has {estimate.TotalEntries} entries, exceeding limit of {_limitSettings.MaxEntriesPerFile}");
        }

        return validation;
    }

    /// <summary>
    /// Calculate ROI (Return on Investment) for caching
    /// </summary>
    public CacheROIAnalysis AnalyzeCacheROI(CacheStatistics cacheStats)
    {
        var analysis = new CacheROIAnalysis();

        // Calculate total savings
        analysis.TotalCharactersCached = cacheStats.TotalCharactersCached;
        analysis.TotalCacheHits = cacheStats.TotalCacheHits;
        analysis.EstimatedSavings = cacheStats.EstimatedSavings;

        // Calculate storage cost (rough estimate)
        var storageCostPerGB = 0.10m; // $0.10 per GB per month
        var cacheSizeGB = cacheStats.TotalSizeBytes / (1024m * 1024m * 1024m);
        analysis.StorageCost = cacheSizeGB * storageCostPerGB;

        // Calculate net savings
        analysis.NetSavings = analysis.EstimatedSavings - analysis.StorageCost;
        analysis.ROIPercentage = analysis.StorageCost > 0
            ? (double)((analysis.NetSavings / analysis.StorageCost) * 100)
            : 100;

        // Calculate efficiency
        analysis.AverageHitsPerEntry = cacheStats.AverageAccessCount;
        analysis.CacheEfficiency = (double)cacheStats.TotalCacheHits / Math.Max(1, cacheStats.TotalEntries);

        // Recommendations
        if (analysis.ROIPercentage < 100)
        {
            analysis.Recommendations.Add("Consider cleaning up rarely used cache entries");
        }

        if (analysis.AverageHitsPerEntry < 2)
        {
            analysis.Recommendations.Add("Low cache reuse - focus on frequently translated content");
        }

        if (cacheSizeGB > 1)
        {
            analysis.Recommendations.Add($"Cache size is {cacheSizeGB:F2} GB - consider archiving old entries");
        }

        return analysis;
    }

    private string ComputeTextHash(string text)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(text.Normalize());
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Information about a subtitle text
    /// </summary>
    private class SubtitleTextInfo
    {
        public string Text { get; set; } = string.Empty;
        public string Hash { get; set; } = string.Empty;
        public int CharacterCount { get; set; }
        public int OccurrenceCount { get; set; }
    }
}

/// <summary>
/// Subtitle document model for cost estimation
/// </summary>
public class SubtitleDocument
{
    public string Format { get; set; } = string.Empty;
    public List<SubtitleEntry> Entries { get; set; } = new();
}

/// <summary>
/// Subtitle entry model
/// </summary>
public class SubtitleEntry
{
    public int Index { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Translation cost estimate
/// </summary>
public class TranslationCostEstimate
{
    public string Provider { get; set; } = "DeepL";
    public string SourceLanguage { get; set; } = string.Empty;
    public string TargetLanguage { get; set; } = string.Empty;
    public int TotalEntries { get; set; }
    public int UniqueTexts { get; set; }
    public int DuplicateTexts { get; set; }
    public int NewTexts { get; set; }
    public int CachedTexts { get; set; }
    public long TotalCharacters { get; set; }
    public long CachedCharacters { get; set; }
    public long BillableCharacters { get; set; }
    public int DeduplicationSavings { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal CostWithoutCache { get; set; }
    public decimal CacheSavings { get; set; }
    public double CacheHitRate { get; set; }
    public double CompressionRatio { get; set; }
    public List<string> Warnings { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

/// <summary>
/// Monthly usage statistics
/// </summary>
public class MonthlyUsageStatistics
{
    public DateTime Month { get; set; }
    public long CharactersTranslated { get; set; }
    public long CharactersCached { get; set; }
    public long CharactersBilled { get; set; }
    public long CharactersRemaining { get; set; }
    public long MonthlyLimit { get; set; }
    public double QuotaUsedPercentage { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal SavedByCaching { get; set; }
    public long DailyAverage { get; set; }
    public long ProjectedMonthlyUsage { get; set; }
}

/// <summary>
/// Translation limit validation result
/// </summary>
public class TranslationLimitValidation
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Cache ROI analysis
/// </summary>
public class CacheROIAnalysis
{
    public long TotalCharactersCached { get; set; }
    public long TotalCacheHits { get; set; }
    public decimal EstimatedSavings { get; set; }
    public decimal StorageCost { get; set; }
    public decimal NetSavings { get; set; }
    public double ROIPercentage { get; set; }
    public double AverageHitsPerEntry { get; set; }
    public double CacheEfficiency { get; set; }
    public List<string> Recommendations { get; set; } = new();
}