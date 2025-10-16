using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services.Translation;

/// <summary>
/// Interface for translation providers (DeepL, Google, Azure, etc.)
/// </summary>
public interface ITranslationProvider
{
    /// <summary>
    /// Provider name (e.g., "DeepL", "Google", "Azure")
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Provider version for compatibility tracking
    /// </summary>
    string Version { get; }

    /// <summary>
    /// Check if provider is configured and available
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if provider is available</returns>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Translate a single text
    /// </summary>
    /// <param name="text">Text to translate</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="sourceLanguage">Source language code (null for auto-detect)</param>
    /// <param name="options">Optional translation options</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Translated text</returns>
    Task<string> TranslateTextAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        TranslationOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Translate multiple texts in batch
    /// </summary>
    /// <param name="texts">Texts to translate</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="sourceLanguage">Source language code (null for auto-detect)</param>
    /// <param name="options">Optional translation options</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Translated texts in same order</returns>
    Task<IList<string>> TranslateBatchAsync(
        IList<string> texts,
        string targetLanguage,
        string? sourceLanguage = null,
        TranslationOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detect language of text
    /// </summary>
    /// <param name="text">Text to analyze</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Detected language code or null</returns>
    Task<string?> DetectLanguageAsync(
        string text,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supported source languages
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of supported source languages</returns>
    Task<IEnumerable<TranslationLanguage>> GetSourceLanguagesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supported target languages
    /// </summary>
    /// <param name="sourceLanguage">Optional source language to filter compatible targets</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of supported target languages</returns>
    Task<IEnumerable<TranslationLanguage>> GetTargetLanguagesAsync(
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get current usage and limits
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Provider-specific usage information</returns>
    Task<ProviderUsageInfo> GetUsageInfoAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate API configuration
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation result with any error messages</returns>
    Task<ValidationResult> ValidateConfigurationAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Translation options for provider-specific settings
/// </summary>
public class TranslationOptions
{
    /// <summary>
    /// Source language (null = auto-detect)
    /// </summary>
    public string? SourceLanguage { get; set; }

    /// <summary>
    /// Skip non-dialogue text
    /// </summary>
    public bool SkipNonDialogue { get; set; } = true;

    /// <summary>
    /// Use translation cache
    /// </summary>
    public bool UseCache { get; set; } = true;

    /// <summary>
    /// Batch size for translation
    /// </summary>
    public int BatchSize { get; set; } = 50;

    /// <summary>
    /// Preserve formatting in translation
    /// </summary>
    public bool PreserveFormatting { get; set; } = true;

    /// <summary>
    /// Split sentences at newlines
    /// </summary>
    public string SplitSentences { get; set; } = "nonewlines";

    /// <summary>
    /// Formality level (default, more, less) for languages that support it
    /// </summary>
    public string Formality { get; set; } = "default";

    /// <summary>
    /// Glossary ID if using custom glossaries
    /// </summary>
    public string? GlossaryId { get; set; }

    /// <summary>
    /// Additional provider-specific options
    /// </summary>
    public Dictionary<string, object> ProviderOptions { get; set; } = new();
}

/// <summary>
/// Provider usage information
/// </summary>
public class ProviderUsageInfo
{
    /// <summary>
    /// Number of characters used
    /// </summary>
    public long CharactersUsed { get; set; }

    /// <summary>
    /// Character limit (0 for unlimited)
    /// </summary>
    public long CharacterLimit { get; set; }

    /// <summary>
    /// When the usage counter resets
    /// </summary>
    public DateTime? ResetDate { get; set; }

    /// <summary>
    /// Whether the account has unlimited usage
    /// </summary>
    public bool IsUnlimited => CharacterLimit <= 0;

    /// <summary>
    /// Remaining characters available
    /// </summary>
    public long CharactersRemaining => IsUnlimited ? long.MaxValue : Math.Max(0, CharacterLimit - CharactersUsed);

    /// <summary>
    /// Usage percentage (0-100)
    /// </summary>
    public double UsagePercentage => IsUnlimited ? 0 : Math.Min(100, (double)CharactersUsed / CharacterLimit * 100);

    /// <summary>
    /// Whether usage is approaching limit (>80%)
    /// </summary>
    public bool IsApproachingLimit => UsagePercentage > 80;

    /// <summary>
    /// Whether usage has exceeded limit
    /// </summary>
    public bool IsOverLimit => !IsUnlimited && CharactersUsed >= CharacterLimit;

    /// <summary>
    /// Additional provider-specific usage data
    /// </summary>
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

/// <summary>
/// Validation result for provider configuration
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// Whether configuration is valid
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Error message if not valid
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Specific validation errors
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Warnings that don't prevent usage
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Create a successful validation result
    /// </summary>
    public static ValidationResult Success()
    {
        return new ValidationResult { IsValid = true };
    }

    /// <summary>
    /// Create a failed validation result
    /// </summary>
    public static ValidationResult Failure(string error)
    {
        return new ValidationResult
        {
            IsValid = false,
            ErrorMessage = error,
            Errors = new List<string> { error }
        };
    }
}

/// <summary>
/// Exception thrown by translation providers
/// </summary>
public class TranslationProviderException : Exception
{
    /// <summary>
    /// Provider that threw the exception
    /// </summary>
    public string Provider { get; set; }

    /// <summary>
    /// Error code from provider
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Whether this is a rate limit error
    /// </summary>
    public bool IsRateLimitError { get; set; }

    /// <summary>
    /// Whether this is a quota exceeded error
    /// </summary>
    public bool IsQuotaError { get; set; }

    /// <summary>
    /// Whether this error is retryable
    /// </summary>
    public bool IsRetryable { get; set; }

    /// <summary>
    /// Suggested retry after duration
    /// </summary>
    public TimeSpan? RetryAfter { get; set; }

    public TranslationProviderException(string provider, string message)
        : base(message)
    {
        Provider = provider;
    }

    public TranslationProviderException(string provider, string message, Exception innerException)
        : base(message, innerException)
    {
        Provider = provider;
    }

    public TranslationProviderException(string provider, string message, string errorCode)
        : base(message)
    {
        Provider = provider;
        ErrorCode = errorCode;
    }
}