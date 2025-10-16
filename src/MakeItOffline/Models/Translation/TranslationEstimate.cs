using System;
using System.Collections.Generic;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Cost estimate for a translation operation
/// </summary>
public class TranslationEstimate
{
    /// <summary>
    /// Subtitle file ID
    /// </summary>
    public int SubtitleFileId { get; set; }

    /// <summary>
    /// Source language code (detected or specified)
    /// </summary>
    public string SourceLanguage { get; set; } = string.Empty;

    /// <summary>
    /// Target language code
    /// </summary>
    public string TargetLanguage { get; set; } = string.Empty;

    /// <summary>
    /// Total number of subtitle entries
    /// </summary>
    public int TotalEntries { get; set; }

    /// <summary>
    /// Number of dialogue entries (excluding non-dialogue like [MUSIC])
    /// </summary>
    public int DialogueEntries { get; set; }

    /// <summary>
    /// Total characters in all entries
    /// </summary>
    public int TotalCharacters { get; set; }

    /// <summary>
    /// Characters that will be retrieved from cache
    /// </summary>
    public int CachedCharacters { get; set; }

    /// <summary>
    /// Characters saved through deduplication
    /// </summary>
    public int DeduplicatedCharacters { get; set; }

    /// <summary>
    /// Characters that will be sent to the translation API
    /// </summary>
    public int BillableCharacters { get; set; }

    /// <summary>
    /// Number of unique texts to translate (after deduplication)
    /// </summary>
    public int UniqueTexts { get; set; }

    /// <summary>
    /// Estimated cost in USD
    /// </summary>
    public decimal EstimatedCost { get; set; }

    /// <summary>
    /// Amount saved through caching in USD
    /// </summary>
    public decimal CacheSavings { get; set; }

    /// <summary>
    /// Amount saved through deduplication in USD
    /// </summary>
    public decimal DeduplicationSavings { get; set; }

    /// <summary>
    /// Total savings (cache + deduplication)
    /// </summary>
    public decimal TotalSavings => CacheSavings + DeduplicationSavings;

    /// <summary>
    /// Percentage of characters from cache
    /// </summary>
    public double CacheHitRate => TotalCharacters > 0
        ? (double)CachedCharacters / TotalCharacters * 100
        : 0;

    /// <summary>
    /// Percentage of characters saved through deduplication
    /// </summary>
    public double DeduplicationRate => TotalCharacters > 0
        ? (double)DeduplicatedCharacters / TotalCharacters * 100
        : 0;

    /// <summary>
    /// Estimated time to complete translation (based on API performance)
    /// </summary>
    public TimeSpan EstimatedDuration { get; set; }

    /// <summary>
    /// Number of API requests required
    /// </summary>
    public int EstimatedApiCalls { get; set; }

    /// <summary>
    /// Translation provider to be used
    /// </summary>
    public string Provider { get; set; } = "DeepL";

    /// <summary>
    /// Warnings or notes about the estimate
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Check if translation will exceed free tier limits
    /// </summary>
    public bool ExceedsFreeTier => BillableCharacters > 500000;

    /// <summary>
    /// Get a summary message for the estimate
    /// </summary>
    public string GetSummary()
    {
        var summary = $"Translating {DialogueEntries} dialogue entries ({TotalCharacters:N0} characters)";

        if (CacheHitRate > 0)
        {
            summary += $", {CacheHitRate:F1}% from cache";
        }

        if (DeduplicationRate > 0)
        {
            summary += $", {DeduplicationRate:F1}% deduplicated";
        }

        if (EstimatedCost > 0)
        {
            summary += $". Estimated cost: ${EstimatedCost:F2}";
        }
        else
        {
            summary += ". Cost: Free";
        }

        if (TotalSavings > 0)
        {
            summary += $" (saved ${TotalSavings:F2})";
        }

        return summary;
    }
}