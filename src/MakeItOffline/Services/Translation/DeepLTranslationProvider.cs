using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DeepL;
using DeepL.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services.Translation;

/// <summary>
/// DeepL API translation provider implementation using DeepL.net library
/// </summary>
public class DeepLTranslationProvider : ITranslationProvider, IDisposable
{
    private readonly DeepLSettings _settings;
    private readonly ILogger<DeepLTranslationProvider>? _logger;
    private readonly SemaphoreSlim _rateLimiter;
    private Translator? _translator;
    private List<TranslationLanguage>? _cachedSourceLanguages;
    private List<TranslationLanguage>? _cachedTargetLanguages;
    private DateTime _languageCacheExpiry = DateTime.MinValue;
    private readonly TimeSpan _languageCacheDuration = TimeSpan.FromHours(24);

    public string Name => "DeepL";
    public string Version => "1.15.0";

    public DeepLTranslationProvider(
        IOptions<DeepLSettings> settings,
        ILogger<DeepLTranslationProvider>? logger = null)
    {
        _settings = settings.Value;
        _logger = logger;
        _rateLimiter = new SemaphoreSlim(_settings.MaxConcurrentRequests, _settings.MaxConcurrentRequests);
    }

    /// <summary>
    /// Get or create the DeepL translator instance
    /// </summary>
    private Translator GetTranslator()
    {
        if (_translator == null)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                throw new TranslationProviderException(Name, "DeepL API key is not configured");
            }

            var options = new TranslatorOptions
            {
                MaximumNetworkRetries = 0, // We handle retries ourselves
                PerRetryConnectionTimeout = TimeSpan.FromSeconds(_settings.RequestTimeoutSeconds)
            };

            _translator = new Translator(_settings.ApiKey, options);
            _logger?.LogDebug("DeepL translator initialized (Free API: {UseFree})", _settings.UseFreeApi);
        }

        return _translator;
    }

    /// <inheritdoc/>
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var translator = GetTranslator();
            var usage = await translator.GetUsageAsync(cancellationToken);
            return usage != null;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "DeepL availability check failed");
            return false;
        }
    }

    /// <inheritdoc/>
    public async Task<string> TranslateTextAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        TranslationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var results = await TranslateBatchAsync(
            new[] { text },
            targetLanguage,
            sourceLanguage,
            options,
            cancellationToken);

        return results.FirstOrDefault() ?? string.Empty;
    }

    /// <inheritdoc/>
    public async Task<IList<string>> TranslateBatchAsync(
        IList<string> texts,
        string targetLanguage,
        string? sourceLanguage = null,
        TranslationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (texts == null || texts.Count == 0)
            return new List<string>();

        // Convert language codes to DeepL format
        var targetLang = TranslationLanguage.ConvertToDeepLCode(targetLanguage);
        if (targetLang == null)
        {
            throw new TranslationProviderException(Name, $"Unsupported target language: {targetLanguage}");
        }

        string? sourceLang = null;
        if (!string.IsNullOrWhiteSpace(sourceLanguage))
        {
            sourceLang = TranslationLanguage.ConvertToDeepLCode(sourceLanguage);
            if (sourceLang == null)
            {
                throw new TranslationProviderException(Name, $"Unsupported source language: {sourceLanguage}");
            }
        }

        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            var translator = GetTranslator();
            var translationOptions = CreateTranslateOptions(targetLang, sourceLang, options);

            _logger?.LogDebug("Translating {Count} texts from {Source} to {Target}",
                texts.Count, sourceLang ?? "auto", targetLang);

            // Retry logic with exponential backoff
            int maxRetries = _settings.RetryAttempts;
            int attempt = 0;

            while (attempt < maxRetries)
            {
                try
                {
                    var results = await translator.TranslateTextAsync(
                        texts,
                        sourceLang,
                        targetLang,
                        translationOptions,
                        cancellationToken);

                    return results.Select(r => r.Text).ToList();
                }
                catch (DeepLException ex) when (attempt < maxRetries - 1 && IsRetryable(ex))
                {
                    attempt++;
                    var delay = TimeSpan.FromMilliseconds(_settings.RetryDelayMs * Math.Pow(2, attempt));
                    _logger?.LogWarning("DeepL translation failed (attempt {Attempt}/{Max}), retrying in {Delay}ms: {Message}",
                        attempt, maxRetries, delay.TotalMilliseconds, ex.Message);
                    await Task.Delay(delay, cancellationToken);
                }
                catch (DeepLException ex)
                {
                    throw HandleDeepLException(ex);
                }
            }

            throw new TranslationProviderException(Name, "Translation failed after maximum retries");
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<string?> DetectLanguageAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            try
            {
                // Translate with auto-detect and capture detected language
                var translator = GetTranslator();
                var result = await translator.TranslateTextAsync(
                    text,
                    null, // Auto-detect
                    "EN", // Target doesn't matter for detection
                    cancellationToken: cancellationToken);

                // DeepL.net doesn't expose detected source language directly
                // We can't reliably detect the source language this way
                return null;
            }
            catch (DeepLException ex)
            {
                _logger?.LogError(ex, "Language detection failed");
                return null;
            }
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<TranslationLanguage>> GetSourceLanguagesAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedSourceLanguages != null && DateTime.UtcNow < _languageCacheExpiry)
            return _cachedSourceLanguages;

        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            var translator = GetTranslator();
            var languages = await translator.GetSourceLanguagesAsync(cancellationToken);

            _cachedSourceLanguages = languages.Select(l => new TranslationLanguage
            {
                Code = l.Code.ToUpperInvariant(),
                Name = l.Name,
                NativeName = l.Name,
                CanBeSource = true,
                CanBeTarget = false
            }).ToList();

            _languageCacheExpiry = DateTime.UtcNow + _languageCacheDuration;
            return _cachedSourceLanguages;
        }
        catch (DeepLException ex)
        {
            _logger?.LogError(ex, "Failed to get source languages");
            // Return static list as fallback
            return TranslationLanguage.GetDeepLSourceLanguages();
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<TranslationLanguage>> GetTargetLanguagesAsync(
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        if (_cachedTargetLanguages != null && DateTime.UtcNow < _languageCacheExpiry)
            return _cachedTargetLanguages;

        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            var translator = GetTranslator();
            var languages = await translator.GetTargetLanguagesAsync(cancellationToken);

            _cachedTargetLanguages = languages.Select(l => new TranslationLanguage
            {
                Code = l.Code.ToUpperInvariant(),
                Name = l.Name,
                NativeName = l.Name,
                CanBeSource = false,
                CanBeTarget = true,
                SupportsFormality = l.SupportsFormality
            }).ToList();

            _languageCacheExpiry = DateTime.UtcNow + _languageCacheDuration;
            return _cachedTargetLanguages;
        }
        catch (DeepLException ex)
        {
            _logger?.LogError(ex, "Failed to get target languages");
            // Return static list as fallback
            return TranslationLanguage.GetDeepLTargetLanguages();
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<ProviderUsageInfo> GetUsageInfoAsync(CancellationToken cancellationToken = default)
    {
        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            var translator = GetTranslator();
            var usage = await translator.GetUsageAsync(cancellationToken);

            var info = new ProviderUsageInfo
            {
                CharactersUsed = usage.Character?.Count ?? 0,
                CharacterLimit = usage.Character?.Limit ?? 0
            };

            // Add additional DeepL-specific data
            if (usage.Document != null)
            {
                info.AdditionalData["DocumentsUsed"] = usage.Document.Count;
                info.AdditionalData["DocumentLimit"] = usage.Document.Limit;
            }

            if (usage.TeamDocument != null)
            {
                info.AdditionalData["TeamDocumentsUsed"] = usage.TeamDocument.Count;
                info.AdditionalData["TeamDocumentLimit"] = usage.TeamDocument.Limit;
            }

            return info;
        }
        catch (DeepLException ex)
        {
            _logger?.LogError(ex, "Failed to get usage info");
            return new ProviderUsageInfo();
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<ValidationResult> ValidateConfigurationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                return ValidationResult.Failure("DeepL API key is not configured");
            }

            // Try to get usage to validate API key
            var isAvailable = await IsAvailableAsync(cancellationToken);
            if (!isAvailable)
            {
                return ValidationResult.Failure("DeepL API key is invalid or service is unavailable");
            }

            var result = ValidationResult.Success();

            // Check if using free API with pro key or vice versa
            if (_settings.UseFreeApi && !_settings.ApiKey.Contains(":fx"))
            {
                result.Warnings.Add("API key appears to be for Pro API but UseFreeApi is set to true");
            }
            else if (!_settings.UseFreeApi && _settings.ApiKey.Contains(":fx"))
            {
                result.Warnings.Add("API key appears to be for Free API but UseFreeApi is set to false");
            }

            return result;
        }
        catch (Exception ex)
        {
            return ValidationResult.Failure($"Configuration validation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Create DeepL translation options from our options
    /// </summary>
    private TextTranslateOptions CreateTranslateOptions(
        string targetLanguage,
        string? sourceLanguage,
        TranslationOptions? options)
    {
        var deepLOptions = new TextTranslateOptions
        {
            PreserveFormatting = options?.PreserveFormatting ?? true,
            TagHandling = options?.PreserveFormatting == true ? "xml" : null
        };

        // Set split sentences option
        if (!string.IsNullOrWhiteSpace(options?.SplitSentences))
        {
            deepLOptions.SentenceSplittingMode = options.SplitSentences.ToLowerInvariant() switch
            {
                "none" => SentenceSplittingMode.Off,
                "nonewlines" => SentenceSplittingMode.NoNewlines,
                "all" => SentenceSplittingMode.All,
                _ => SentenceSplittingMode.NoNewlines
            };
        }

        // Set formality if supported by target language
        if (!string.IsNullOrWhiteSpace(options?.Formality) && options.Formality != "default")
        {
            var targetLang = TranslationLanguage.FindByCode(targetLanguage);
            if (targetLang?.SupportsFormality == true)
            {
                deepLOptions.Formality = options.Formality.ToLowerInvariant() switch
                {
                    "more" => Formality.More,
                    "less" => Formality.Less,
                    "prefer_more" => Formality.PreferMore,
                    "prefer_less" => Formality.PreferLess,
                    _ => Formality.Default
                };
            }
        }

        // Add glossary if specified
        if (!string.IsNullOrWhiteSpace(options?.GlossaryId))
        {
            deepLOptions.GlossaryId = options.GlossaryId;
        }

        return deepLOptions;
    }

    /// <summary>
    /// Handle DeepL exceptions and convert to our exception type
    /// </summary>
    private TranslationProviderException HandleDeepLException(DeepLException ex)
    {
        var providerEx = new TranslationProviderException(Name, ex.Message, ex);

        // Determine error type based on status code
        if (ex is ConnectionException connEx)
        {
            // Network or connection errors are retryable
            providerEx.IsRetryable = true;
            _logger?.LogWarning(ex, "DeepL connection error");
        }
        else if (ex is QuotaExceededException)
        {
            providerEx.IsQuotaError = true;
            providerEx.ErrorCode = "456";
            _logger?.LogError(ex, "DeepL quota exceeded");
        }
        else if (ex is TooManyRequestsException rateLimitEx)
        {
            providerEx.IsRateLimitError = true;
            providerEx.IsRetryable = true;
            providerEx.ErrorCode = "429";

            // Default retry after 60 seconds for rate limits
            providerEx.RetryAfter = TimeSpan.FromSeconds(60);

            _logger?.LogWarning(ex, "DeepL rate limit exceeded, retry after {Seconds}s",
                providerEx.RetryAfter.Value.TotalSeconds);
        }
        else if (ex is AuthorizationException)
        {
            providerEx.ErrorCode = "403";
            _logger?.LogError(ex, "DeepL authorization failed");
        }
        else if (ex is NotFoundException)
        {
            providerEx.ErrorCode = "404";
            _logger?.LogError(ex, "DeepL resource not found");
        }
        else if (ex is DocumentTranslationException docEx)
        {
            providerEx.ErrorCode = docEx.DocumentHandle?.ToString() ?? "document_error";
            _logger?.LogError(ex, "DeepL document translation error");
        }
        else
        {
            // Generic DeepL error
            providerEx.IsRetryable = true;
            _logger?.LogError(ex, "DeepL translation error");
        }

        return providerEx;
    }

    /// <summary>
    /// Check if exception is retryable
    /// </summary>
    private bool IsRetryable(DeepLException ex)
    {
        return ex is ConnectionException ||
               ex is TooManyRequestsException ||
               (ex.Message?.Contains("timeout", StringComparison.OrdinalIgnoreCase) ?? false) ||
               (ex.Message?.Contains("unavailable", StringComparison.OrdinalIgnoreCase) ?? false);
    }

    /// <summary>
    /// Dispose resources
    /// </summary>
    public void Dispose()
    {
        _rateLimiter?.Dispose();
        _translator?.Dispose();
    }
}