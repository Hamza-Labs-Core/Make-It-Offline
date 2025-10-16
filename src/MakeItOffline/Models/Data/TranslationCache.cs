using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity for caching translations to minimize API costs
/// </summary>
[Table("TranslationCache")]
[Index(nameof(SourceTextHash), nameof(SourceLanguage), nameof(TargetLanguage), nameof(Provider), Name = "IX_TranslationCache_Unique", IsUnique = true)]
[Index(nameof(SourceTextHash), nameof(SourceLanguage), nameof(TargetLanguage), Name = "IX_TranslationCache_Lookup")]
[Index(nameof(LastAccessedAt), Name = "IX_TranslationCache_Access")]
public class TranslationCache
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public int Id { get; set; }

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
    /// SHA-256 hash of the source text for efficient lookup
    /// </summary>
    [Required]
    [MaxLength(64)]
    public required string SourceTextHash { get; set; }

    /// <summary>
    /// Original source text
    /// </summary>
    [Required]
    public required string SourceText { get; set; }

    /// <summary>
    /// Translated text
    /// </summary>
    [Required]
    public required string TranslatedText { get; set; }

    /// <summary>
    /// Number of characters in source text
    /// </summary>
    public int CharacterCount { get; set; }

    /// <summary>
    /// Translation provider name (e.g., "DeepL", "Google", "Azure")
    /// </summary>
    [MaxLength(50)]
    public string Provider { get; set; } = "DeepL";

    /// <summary>
    /// Provider API version for compatibility tracking
    /// </summary>
    [MaxLength(20)]
    public string? ProviderVersion { get; set; }

    /// <summary>
    /// When this translation was first cached
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this translation was last accessed (for LRU eviction)
    /// </summary>
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Number of times this translation has been used from cache
    /// </summary>
    public int AccessCount { get; set; } = 1;

    /// <summary>
    /// Additional metadata as JSON (e.g., formality level, glossary used)
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Update access tracking when cache entry is used
    /// </summary>
    public void RecordAccess()
    {
        LastAccessedAt = DateTime.UtcNow;
        AccessCount++;
    }

    /// <summary>
    /// Calculate age of cache entry
    /// </summary>
    public TimeSpan GetAge()
    {
        return DateTime.UtcNow - CreatedAt;
    }

    /// <summary>
    /// Calculate time since last access
    /// </summary>
    public TimeSpan GetTimeSinceLastAccess()
    {
        return DateTime.UtcNow - LastAccessedAt;
    }

    /// <summary>
    /// Check if cache entry is expired based on age limit
    /// </summary>
    public bool IsExpired(TimeSpan maxAge)
    {
        return GetAge() > maxAge;
    }

    /// <summary>
    /// Get cache efficiency score (higher score = more valuable to keep)
    /// </summary>
    public double GetEfficiencyScore()
    {
        var ageInDays = GetAge().TotalDays;
        var daysSinceAccess = GetTimeSinceLastAccess().TotalDays;

        // Higher access count and recent access = higher score
        // Older entries with low access = lower score
        if (ageInDays == 0) ageInDays = 0.1; // Prevent division by zero
        if (daysSinceAccess == 0) daysSinceAccess = 0.1;

        return (AccessCount * CharacterCount) / (ageInDays * daysSinceAccess);
    }
}