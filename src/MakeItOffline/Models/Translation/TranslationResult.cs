using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Result of a subtitle translation operation
/// </summary>
public class TranslationResult
{
    /// <summary>
    /// Indicates whether the translation was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if translation failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// ID of the original subtitle file
    /// </summary>
    public int SubtitleFileId { get; set; }

    /// <summary>
    /// ID of the newly created translated subtitle file
    /// </summary>
    public int? NewSubtitleFileId { get; set; }

    /// <summary>
    /// Path to the translated subtitle file
    /// </summary>
    public string? OutputFilePath { get; set; }

    /// <summary>
    /// Detected or specified source language code
    /// </summary>
    public string SourceLanguage { get; set; } = string.Empty;

    /// <summary>
    /// Target language code
    /// </summary>
    public string TargetLanguage { get; set; } = string.Empty;

    /// <summary>
    /// Total number of characters processed
    /// </summary>
    public int TotalCharacters { get; set; }

    /// <summary>
    /// Number of characters retrieved from cache
    /// </summary>
    public int CachedCharacters { get; set; }

    /// <summary>
    /// Number of characters that were billed (sent to API)
    /// </summary>
    public int BillableCharacters { get; set; }

    /// <summary>
    /// Characters saved through deduplication
    /// </summary>
    public int DeduplicatedCharacters { get; set; }

    /// <summary>
    /// Estimated cost in USD
    /// </summary>
    public decimal EstimatedCost { get; set; }

    /// <summary>
    /// Time taken for translation
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Number of subtitle entries translated
    /// </summary>
    public int EntriesTranslated { get; set; }

    /// <summary>
    /// Number of unique texts after deduplication
    /// </summary>
    public int UniqueTextsTranslated { get; set; }

    /// <summary>
    /// Translation provider used
    /// </summary>
    public string Provider { get; set; } = "DeepL";

    /// <summary>
    /// Cache hit rate (percentage of characters from cache)
    /// </summary>
    public double CacheHitRate => TotalCharacters > 0
        ? (double)CachedCharacters / TotalCharacters * 100
        : 0;

    /// <summary>
    /// Deduplication rate (percentage of characters saved through deduplication)
    /// </summary>
    public double DeduplicationRate => TotalCharacters > 0
        ? (double)DeduplicatedCharacters / TotalCharacters * 100
        : 0;

    /// <summary>
    /// Create a failure result
    /// </summary>
    public static TranslationResult Failure(int subtitleFileId, string errorMessage)
    {
        return new TranslationResult
        {
            Success = false,
            SubtitleFileId = subtitleFileId,
            ErrorMessage = errorMessage
        };
    }

    /// <summary>
    /// Create a success result
    /// </summary>
    public static TranslationResult Successful(int subtitleFileId, string outputPath)
    {
        return new TranslationResult
        {
            Success = true,
            SubtitleFileId = subtitleFileId,
            OutputFilePath = outputPath
        };
    }
}

/// <summary>
/// Result of a batch translation operation
/// </summary>
public class BatchTranslationResult
{
    /// <summary>
    /// Individual translation results for each subtitle file
    /// </summary>
    public List<TranslationResult> Results { get; set; } = new();

    /// <summary>
    /// Number of successfully translated files
    /// </summary>
    public int SuccessCount => Results.Count(r => r.Success);

    /// <summary>
    /// Total estimated cost for all translations
    /// </summary>
    public decimal TotalEstimatedCost => Results.Sum(r => r.EstimatedCost);

    /// <summary>
    /// Total characters processed across all files
    /// </summary>
    public int TotalCharacters => Results.Sum(r => r.TotalCharacters);

    /// <summary>
    /// Total characters retrieved from cache
    /// </summary>
    public int TotalCachedCharacters => Results.Sum(r => r.CachedCharacters);

    /// <summary>
    /// Total billable characters across all files
    /// </summary>
    public int TotalBillableCharacters => Results.Sum(r => r.BillableCharacters);

    /// <summary>
    /// Overall cache hit rate percentage
    /// </summary>
    public double OverallCacheHitRate => TotalCharacters > 0
        ? (double)TotalCachedCharacters / TotalCharacters * 100
        : 0;
}