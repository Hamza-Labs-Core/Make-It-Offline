using System;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Settings for subtitle translation feature
/// </summary>
public class TranslationSettings
{
    /// <summary>
    /// DeepL configuration
    /// </summary>
    public DeepLSettings DeepL { get; set; } = new DeepLSettings();

    /// <summary>
    /// Cache configuration
    /// </summary>
    public TranslationCacheSettings Cache { get; set; } = new TranslationCacheSettings();

    /// <summary>
    /// Default translation options
    /// </summary>
    public TranslationDefaultSettings Defaults { get; set; } = new TranslationDefaultSettings();

    /// <summary>
    /// Translation limits and warnings
    /// </summary>
    public TranslationLimitSettings Limits { get; set; } = new TranslationLimitSettings();

    /// <summary>
    /// Default translation provider (DeepL, Google, Azure)
    /// </summary>
    public string DefaultProvider { get; set; } = "DeepL";
}

/// <summary>
/// DeepL API configuration
/// </summary>
public class DeepLSettings
{
    /// <summary>
    /// DeepL API key (encrypted in production)
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Use free API tier (api-free.deepl.com) instead of pro
    /// </summary>
    public bool UseFreeApi { get; set; } = true;

    /// <summary>
    /// Maximum concurrent requests to DeepL API
    /// </summary>
    public int MaxConcurrentRequests { get; set; } = 5;

    /// <summary>
    /// Request timeout in seconds
    /// </summary>
    public int RequestTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum text length per request (DeepL limit: 128KB)
    /// </summary>
    public int MaxTextLength { get; set; } = 128000;

    /// <summary>
    /// Maximum number of texts per batch request
    /// </summary>
    public int MaxTextsPerRequest { get; set; } = 50;

    /// <summary>
    /// Number of retry attempts for failed requests
    /// </summary>
    public int RetryAttempts { get; set; } = 3;

    /// <summary>
    /// Base delay in milliseconds for exponential backoff
    /// </summary>
    public int RetryDelayMs { get; set; } = 1000;

    /// <summary>
    /// Get base URL based on API type
    /// </summary>
    public string GetBaseUrl()
    {
        return UseFreeApi
            ? "https://api-free.deepl.com/v2"
            : "https://api.deepl.com/v2";
    }

    /// <summary>
    /// Get timeout as TimeSpan
    /// </summary>
    public TimeSpan GetTimeout()
    {
        return TimeSpan.FromSeconds(RequestTimeoutSeconds);
    }
}

/// <summary>
/// Translation cache settings
/// </summary>
public class TranslationCacheSettings
{
    /// <summary>
    /// Enable translation caching
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Cache expiration in days
    /// </summary>
    public int ExpirationDays { get; set; } = 365;

    /// <summary>
    /// Maximum cache size in MB
    /// </summary>
    public int MaxSizeMB { get; set; } = 500;

    /// <summary>
    /// Cache cleanup interval in hours
    /// </summary>
    public int CleanupIntervalHours { get; set; } = 24;

    /// <summary>
    /// Enable LRU (Least Recently Used) eviction
    /// </summary>
    public bool EnableLRUEviction { get; set; } = true;

    /// <summary>
    /// Minimum access count to preserve during cleanup
    /// </summary>
    public int MinAccessCountToPreserve { get; set; } = 2;

    /// <summary>
    /// Get expiration as TimeSpan
    /// </summary>
    public TimeSpan GetExpiration()
    {
        return TimeSpan.FromDays(ExpirationDays);
    }

    /// <summary>
    /// Get cleanup interval as TimeSpan
    /// </summary>
    public TimeSpan GetCleanupInterval()
    {
        return TimeSpan.FromHours(CleanupIntervalHours);
    }

    /// <summary>
    /// Get max size in bytes
    /// </summary>
    public long GetMaxSizeBytes()
    {
        return MaxSizeMB * 1024L * 1024L;
    }
}

/// <summary>
/// Default translation options
/// </summary>
public class TranslationDefaultSettings
{
    /// <summary>
    /// Skip non-dialogue content like [MUSIC], [APPLAUSE]
    /// </summary>
    public bool SkipNonDialogue { get; set; } = true;

    /// <summary>
    /// Preserve formatting tags in subtitles
    /// </summary>
    public bool PreserveFormatting { get; set; } = true;

    /// <summary>
    /// Auto-detect source language if not specified
    /// </summary>
    public bool AutoDetectLanguage { get; set; } = true;

    /// <summary>
    /// Batch size for translation requests
    /// </summary>
    public int BatchSize { get; set; } = 50;

    /// <summary>
    /// Output file pattern for translated subtitles
    /// {video} = video name, {lang} = language code, {format} = file format
    /// </summary>
    public string OutputFilePattern { get; set; } = "{video}.{lang}.{format}";

    /// <summary>
    /// Overwrite existing translated files
    /// </summary>
    public bool OverwriteExisting { get; set; } = false;

    /// <summary>
    /// Preserve original subtitle timing
    /// </summary>
    public bool PreserveTiming { get; set; } = true;

    /// <summary>
    /// Split long sentences at subtitle boundaries
    /// </summary>
    public string SplitSentences { get; set; } = "nonewlines";

    /// <summary>
    /// Formality level for languages that support it (default, more, less)
    /// </summary>
    public string Formality { get; set; } = "default";
}

/// <summary>
/// Translation limits and warnings
/// </summary>
public class TranslationLimitSettings
{
    /// <summary>
    /// Character count warning threshold
    /// </summary>
    public int CharacterWarningThreshold { get; set; } = 400000;

    /// <summary>
    /// Maximum file size in bytes (5MB default)
    /// </summary>
    public int MaxFileSize { get; set; } = 5242880;

    /// <summary>
    /// Maximum number of entries per subtitle file
    /// </summary>
    public int MaxEntriesPerFile { get; set; } = 10000;

    /// <summary>
    /// Monthly character limit for free tier
    /// </summary>
    public int MonthlyCharacterLimit { get; set; } = 500000;

    /// <summary>
    /// Cost per million characters in USD (for pro accounts)
    /// </summary>
    public decimal CostPerMillionCharacters { get; set; } = 20.00m;

    /// <summary>
    /// Enable cost warnings before translation
    /// </summary>
    public bool EnableCostWarnings { get; set; } = true;

    /// <summary>
    /// Maximum cost threshold in USD before warning
    /// </summary>
    public decimal MaxCostWarningThreshold { get; set; } = 5.00m;

    /// <summary>
    /// Get max file size in MB
    /// </summary>
    public double GetMaxFileSizeMB()
    {
        return MaxFileSize / 1048576.0;
    }

    /// <summary>
    /// Calculate estimated cost for character count
    /// </summary>
    public decimal CalculateCost(int characterCount)
    {
        if (characterCount <= MonthlyCharacterLimit)
            return 0; // Free tier

        var billableChars = characterCount - MonthlyCharacterLimit;
        return (billableChars / 1000000m) * CostPerMillionCharacters;
    }
}