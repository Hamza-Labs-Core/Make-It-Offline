using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Models.Translation;

namespace MakeItOffline.Avalonia.Services.Translation;

/// <summary>
/// Service for translating subtitle files
/// </summary>
public interface ITranslationService
{
    /// <summary>
    /// Translate a subtitle file to target language
    /// </summary>
    Task<TranslationResult> TranslateSubtitleAsync(
        int subtitleFileId,
        string targetLanguage,
        TranslationOptions? options = null,
        IProgress<TranslationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estimate translation cost before executing
    /// </summary>
    Task<TranslationEstimate> EstimateCostAsync(
        int subtitleFileId,
        string targetLanguage);

    /// <summary>
    /// Get available target languages for translation
    /// </summary>
    Task<IEnumerable<TranslationLanguage>> GetAvailableLanguagesAsync();

    /// <summary>
    /// Get current API usage statistics
    /// </summary>
    Task<TranslationUsageStats> GetUsageStatsAsync();

    /// <summary>
    /// Clear translation cache
    /// </summary>
    Task<int> ClearCacheAsync();

    /// <summary>
    /// Translate multiple subtitle files in batch
    /// </summary>
    Task<BatchTranslationResult> TranslateSubtitleBatchAsync(
        List<int> subtitleFileIds,
        string targetLanguage,
        TranslationOptions? options = null,
        IProgress<MakeItOffline.Models.Translation.BatchTranslationProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

// Batch translation result - temporary until full implementation
public class BatchTranslationResult
{
    public List<TranslationResult> Results { get; set; } = new();
    public int SuccessCount { get; set; }
    public decimal TotalEstimatedCost { get; set; }
}
