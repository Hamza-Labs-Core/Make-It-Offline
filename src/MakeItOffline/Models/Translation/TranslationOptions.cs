using System.Collections.Generic;

namespace MakeItOffline.Models.Translation;

/// <summary>
/// Options for subtitle translation
/// </summary>
public class TranslationOptions
{
    /// <summary>
    /// Skip non-dialogue content like [MUSIC], [APPLAUSE], etc.
    /// </summary>
    public bool SkipNonDialogue { get; set; } = true;

    /// <summary>
    /// Preserve HTML/formatting tags in subtitles
    /// </summary>
    public bool PreserveFormatting { get; set; } = true;

    /// <summary>
    /// Auto-detect source language if not specified
    /// </summary>
    public bool AutoDetectSourceLanguage { get; set; } = true;

    /// <summary>
    /// Source language code (optional, null for auto-detect)
    /// </summary>
    public string? SourceLanguage { get; set; }

    /// <summary>
    /// Maximum number of texts to send per API request
    /// </summary>
    public int BatchSize { get; set; } = 50;

    /// <summary>
    /// Use cache for previously translated texts
    /// </summary>
    public bool UseCache { get; set; } = true;

    /// <summary>
    /// Enable deduplication to reduce API calls
    /// </summary>
    public bool EnableDeduplication { get; set; } = true;

    /// <summary>
    /// Translation provider to use (null for default)
    /// </summary>
    public string? Provider { get; set; }

    /// <summary>
    /// Output file name pattern
    /// {video} = video name, {lang} = language code, {format} = subtitle format
    /// </summary>
    public string OutputFilePattern { get; set; } = "{video}.{lang}.{format}";

    /// <summary>
    /// Overwrite existing translation if it exists
    /// </summary>
    public bool OverwriteExisting { get; set; } = false;

    /// <summary>
    /// Maximum retries for failed API calls
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Delay between retries in milliseconds
    /// </summary>
    public int RetryDelayMs { get; set; } = 1000;

    /// <summary>
    /// Timeout for API calls in seconds
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Filter out entries shorter than this character count
    /// </summary>
    public int MinCharacterLength { get; set; } = 0;

    /// <summary>
    /// Split long texts that exceed API limits
    /// </summary>
    public bool SplitLongTexts { get; set; } = true;

    /// <summary>
    /// Maximum characters per text (API limit)
    /// </summary>
    public int MaxTextLength { get; set; } = 5000;

    /// <summary>
    /// Preserve speaker names in dialogue (e.g., "John: Hello")
    /// </summary>
    public bool PreserveSpeakerNames { get; set; } = true;

    /// <summary>
    /// Create default options
    /// </summary>
    public static TranslationOptions Default => new();

    /// <summary>
    /// Create options for fast translation (less accurate but quicker)
    /// </summary>
    public static TranslationOptions Fast => new()
    {
        BatchSize = 100,
        EnableDeduplication = true,
        UseCache = true,
        MaxRetries = 1,
        RetryDelayMs = 500
    };

    /// <summary>
    /// Create options for accurate translation (slower but more precise)
    /// </summary>
    public static TranslationOptions Accurate => new()
    {
        BatchSize = 25,
        PreserveFormatting = true,
        PreserveSpeakerNames = true,
        MaxRetries = 5,
        RetryDelayMs = 2000,
        SplitLongTexts = false
    };

    /// <summary>
    /// Create options for minimal cost (maximum optimization)
    /// </summary>
    public static TranslationOptions MinimalCost => new()
    {
        SkipNonDialogue = true,
        EnableDeduplication = true,
        UseCache = true,
        MinCharacterLength = 2,
        BatchSize = 50
    };

    /// <summary>
    /// Validate options
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (BatchSize < 1 || BatchSize > 100)
            errors.Add("BatchSize must be between 1 and 100");

        if (MaxRetries < 0 || MaxRetries > 10)
            errors.Add("MaxRetries must be between 0 and 10");

        if (TimeoutSeconds < 5 || TimeoutSeconds > 300)
            errors.Add("TimeoutSeconds must be between 5 and 300");

        if (MaxTextLength < 100 || MaxTextLength > 128000)
            errors.Add("MaxTextLength must be between 100 and 128000");

        if (string.IsNullOrWhiteSpace(OutputFilePattern))
            errors.Add("OutputFilePattern cannot be empty");

        return errors;
    }
}