using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity for tracking translation history and statistics
/// </summary>
[Table("TranslationHistory")]
[Index(nameof(SubtitleFileId), Name = "IX_TranslationHistory_SubtitleFile")]
[Index(nameof(StartedAt), Name = "IX_TranslationHistory_StartedAt")]
[Index(nameof(Status), Name = "IX_TranslationHistory_Status")]
public class TranslationHistory
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Source subtitle file ID
    /// </summary>
    public int SubtitleFileId { get; set; }

    /// <summary>
    /// Source subtitle file
    /// </summary>
    [ForeignKey(nameof(SubtitleFileId))]
    public SubtitleFile? SubtitleFile { get; set; }

    /// <summary>
    /// Resulting translated subtitle file ID
    /// </summary>
    public int? ResultSubtitleFileId { get; set; }

    /// <summary>
    /// Resulting translated subtitle file
    /// </summary>
    [ForeignKey(nameof(ResultSubtitleFileId))]
    public SubtitleFile? ResultSubtitleFile { get; set; }

    /// <summary>
    /// Source language code (ISO 639-1)
    /// </summary>
    [Required]
    [MaxLength(10)]
    public required string SourceLanguage { get; set; }

    /// <summary>
    /// Target language code (ISO 639-1)
    /// </summary>
    [Required]
    [MaxLength(10)]
    public required string TargetLanguage { get; set; }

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
    /// Estimated cost in USD
    /// </summary>
    [Column(TypeName = "decimal(10,4)")]
    public decimal EstimatedCost { get; set; }

    /// <summary>
    /// When the translation started
    /// </summary>
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the translation completed or failed
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Translation status: pending, in_progress, completed, failed, cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "pending";

    /// <summary>
    /// Error message if translation failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Path to the resulting translated subtitle file
    /// </summary>
    [MaxLength(500)]
    public string? ResultFilePath { get; set; }

    /// <summary>
    /// Translation provider used (e.g., "DeepL", "Google", "Azure")
    /// </summary>
    [MaxLength(50)]
    public string Provider { get; set; } = "DeepL";

    /// <summary>
    /// Number of subtitle entries translated
    /// </summary>
    public int EntriesTranslated { get; set; }

    /// <summary>
    /// Number of unique texts (after deduplication)
    /// </summary>
    public int UniqueTexts { get; set; }

    /// <summary>
    /// Cache hit rate percentage (0-100)
    /// </summary>
    public double CacheHitRate { get; set; }

    /// <summary>
    /// Additional metadata as JSON (e.g., options used, statistics)
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Mark translation as in progress
    /// </summary>
    public void MarkInProgress()
    {
        Status = "in_progress";
    }

    /// <summary>
    /// Mark translation as completed successfully
    /// </summary>
    public void MarkCompleted(int? resultSubtitleFileId, string? resultFilePath)
    {
        Status = "completed";
        CompletedAt = DateTime.UtcNow;
        ResultSubtitleFileId = resultSubtitleFileId;
        ResultFilePath = resultFilePath;
        CalculateCacheHitRate();
    }

    /// <summary>
    /// Mark translation as failed
    /// </summary>
    public void MarkFailed(string errorMessage)
    {
        Status = "failed";
        CompletedAt = DateTime.UtcNow;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Mark translation as cancelled
    /// </summary>
    public void MarkCancelled()
    {
        Status = "cancelled";
        CompletedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Calculate cache hit rate
    /// </summary>
    private void CalculateCacheHitRate()
    {
        if (TotalCharacters > 0)
        {
            CacheHitRate = (double)CachedCharacters / TotalCharacters * 100;
        }
        else
        {
            CacheHitRate = 0;
        }
    }

    /// <summary>
    /// Get translation duration
    /// </summary>
    public TimeSpan? GetDuration()
    {
        if (CompletedAt.HasValue)
        {
            return CompletedAt.Value - StartedAt;
        }
        return null;
    }

    /// <summary>
    /// Get amount saved by using cache
    /// </summary>
    public decimal GetCacheSavings()
    {
        if (TotalCharacters > 0 && EstimatedCost > 0)
        {
            var costPerChar = EstimatedCost / BillableCharacters;
            return CachedCharacters * costPerChar;
        }
        return 0;
    }

    /// <summary>
    /// Check if translation was successful
    /// </summary>
    public bool IsSuccessful()
    {
        return Status == "completed";
    }

    /// <summary>
    /// Check if translation is still running
    /// </summary>
    public bool IsRunning()
    {
        return Status == "in_progress";
    }

    /// <summary>
    /// Format duration for display
    /// </summary>
    public string GetFormattedDuration()
    {
        var duration = GetDuration();
        if (duration == null) return "N/A";

        var ts = duration.Value;
        if (ts.TotalSeconds < 60)
            return $"{ts.Seconds}s";
        if (ts.TotalMinutes < 60)
            return $"{ts.Minutes}m {ts.Seconds}s";
        return $"{ts.Hours}h {ts.Minutes}m {ts.Seconds}s";
    }
}