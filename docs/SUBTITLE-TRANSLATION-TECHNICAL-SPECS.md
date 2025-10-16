# Subtitle Translation Technical Specifications

## File Structure

```
src/MakeItOffline/
├── Models/
│   ├── Data/
│   │   ├── TranslationCache.cs          # Cache entity
│   │   └── TranslationHistory.cs        # History entity
│   └── Translation/
│       ├── TranslationOptions.cs        # Configuration options
│       ├── TranslationResult.cs         # Result models
│       ├── TranslationProgress.cs       # Progress tracking
│       ├── TranslationCostEstimate.cs   # Cost estimation
│       └── TranslationLanguage.cs       # Language support
├── Services/
│   ├── Translation/
│   │   ├── ITranslationService.cs       # Main service interface
│   │   ├── TranslationService.cs        # Core implementation
│   │   ├── ITranslationProvider.cs      # Provider abstraction
│   │   ├── DeepLTranslationProvider.cs  # DeepL implementation
│   │   └── TranslationCacheService.cs   # Cache management
│   └── Subtitle/
│       ├── ISubtitleParser.cs           # Parser interface
│       ├── SrtSubtitleParser.cs         # SRT parser
│       ├── VttSubtitleParser.cs         # VTT parser
│       └── SubtitleParserFactory.cs     # Parser factory
├── Data/
│   └── Repositories/
│       ├── ITranslationCacheRepository.cs
│       ├── TranslationCacheRepository.cs
│       ├── ITranslationHistoryRepository.cs
│       └── TranslationHistoryRepository.cs
├── ViewModels/
│   └── Dialogs/
│       └── TranslateSubtitleViewModel.cs
└── Views/
    └── Dialogs/
        └── TranslateSubtitleWindow.axaml
```

## Core Interfaces Implementation

### ITranslationService.cs

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Translation;

namespace MakeItOffline.Avalonia.Services.Translation;

/// <summary>
/// Service for translating subtitle files using various providers
/// </summary>
public interface ITranslationService
{
    /// <summary>
    /// Translate a subtitle file to target language
    /// </summary>
    /// <param name="subtitleFileId">ID of the subtitle file to translate</param>
    /// <param name="targetLanguage">Target language code (ISO 639-1)</param>
    /// <param name="options">Translation options</param>
    /// <param name="progress">Progress reporter</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Translation result with new subtitle file information</returns>
    Task<TranslationResult> TranslateSubtitleAsync(
        int subtitleFileId,
        string targetLanguage,
        TranslationOptions? options = null,
        IProgress<TranslationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Translate multiple subtitle files in batch
    /// </summary>
    /// <param name="subtitleFileIds">IDs of subtitle files to translate</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="options">Translation options</param>
    /// <param name="progress">Progress reporter for batch operation</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Batch translation results</returns>
    Task<BatchTranslationResult> TranslateSubtitleBatchAsync(
        IEnumerable<int> subtitleFileIds,
        string targetLanguage,
        TranslationOptions? options = null,
        IProgress<BatchTranslationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estimate translation cost before executing
    /// </summary>
    /// <param name="subtitleFileId">ID of the subtitle file</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <returns>Cost estimate including cached vs billable characters</returns>
    Task<TranslationCostEstimate> EstimateCostAsync(
        int subtitleFileId,
        string targetLanguage);

    /// <summary>
    /// Get available target languages for translation
    /// </summary>
    /// <param name="sourceLanguage">Optional source language to filter compatible targets</param>
    /// <returns>List of available translation languages</returns>
    Task<IEnumerable<TranslationLanguage>> GetAvailableLanguagesAsync(
        string? sourceLanguage = null);

    /// <summary>
    /// Get translation history for a video
    /// </summary>
    /// <param name="videoId">Video ID</param>
    /// <returns>List of translation history entries</returns>
    Task<IEnumerable<TranslationHistory>> GetTranslationHistoryAsync(int videoId);

    /// <summary>
    /// Get current API usage statistics
    /// </summary>
    /// <returns>Usage statistics including quota and character counts</returns>
    Task<TranslationUsageStats> GetUsageStatsAsync();

    /// <summary>
    /// Clear translation cache
    /// </summary>
    /// <param name="olderThan">Optional: only clear entries older than this date</param>
    /// <returns>Number of cache entries cleared</returns>
    Task<int> ClearCacheAsync(DateTime? olderThan = null);
}
```

### ITranslationProvider.cs

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Translation;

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
    /// Check if provider is configured and available
    /// </summary>
    Task<bool> IsAvailableAsync();

    /// <summary>
    /// Translate a single text
    /// </summary>
    /// <param name="text">Text to translate</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="sourceLanguage">Source language code (null for auto-detect)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Translated text</returns>
    Task<string> TranslateTextAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Translate multiple texts in batch
    /// </summary>
    /// <param name="texts">Texts to translate</param>
    /// <param name="targetLanguage">Target language code</param>
    /// <param name="sourceLanguage">Source language code (null for auto-detect)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Translated texts in same order</returns>
    Task<IList<string>> TranslateBatchAsync(
        IList<string> texts,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supported languages
    /// </summary>
    /// <returns>List of supported languages with codes and names</returns>
    Task<IEnumerable<TranslationLanguage>> GetSupportedLanguagesAsync();

    /// <summary>
    /// Get current usage and limits
    /// </summary>
    /// <returns>Provider-specific usage information</returns>
    Task<ProviderUsageInfo> GetUsageInfoAsync();
}

/// <summary>
/// Provider usage information
/// </summary>
public class ProviderUsageInfo
{
    public long CharactersUsed { get; set; }
    public long CharacterLimit { get; set; }
    public DateTime? ResetDate { get; set; }
    public bool IsUnlimited => CharacterLimit <= 0;
    public long CharactersRemaining => IsUnlimited ? long.MaxValue : CharacterLimit - CharactersUsed;
    public double UsagePercentage => IsUnlimited ? 0 : (double)CharactersUsed / CharacterLimit * 100;
}
```

### ISubtitleParser.cs

```csharp
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Translation;

namespace MakeItOffline.Avalonia.Services.Subtitle;

/// <summary>
/// Interface for parsing and writing subtitle files
/// </summary>
public interface ISubtitleParser
{
    /// <summary>
    /// Check if parser supports the format
    /// </summary>
    /// <param name="format">File format (srt, vtt, ass, etc.)</param>
    bool SupportsFormat(string format);

    /// <summary>
    /// Parse subtitle file into structured document
    /// </summary>
    /// <param name="filePath">Path to subtitle file</param>
    /// <returns>Parsed subtitle document</returns>
    Task<SubtitleDocument> ParseAsync(string filePath);

    /// <summary>
    /// Write subtitle document back to file
    /// </summary>
    /// <param name="document">Subtitle document to write</param>
    /// <param name="filePath">Output file path</param>
    Task WriteAsync(SubtitleDocument document, string filePath);
}
```

## Model Definitions

### TranslationOptions.cs

```csharp
namespace MakeItOffline.Avalonia.Models.Translation;

/// <summary>
/// Options for subtitle translation
/// </summary>
public class TranslationOptions
{
    /// <summary>
    /// Skip non-dialogue content like [MUSIC], [APPLAUSE]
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
    /// Translation provider to use (null for default)
    /// </summary>
    public string? Provider { get; set; }

    /// <summary>
    /// Output file name pattern ({video} = video name, {lang} = language code)
    /// </summary>
    public string OutputFilePattern { get; set; } = "{video}.{lang}.srt";

    /// <summary>
    /// Overwrite existing translation if it exists
    /// </summary>
    public bool OverwriteExisting { get; set; } = false;
}
```

### TranslationResult.cs

```csharp
using System;

namespace MakeItOffline.Avalonia.Models.Translation;

/// <summary>
/// Result of a subtitle translation operation
/// </summary>
public class TranslationResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int SubtitleFileId { get; set; }
    public int? NewSubtitleFileId { get; set; }
    public string? OutputFilePath { get; set; }
    public string SourceLanguage { get; set; } = string.Empty;
    public string TargetLanguage { get; set; } = string.Empty;
    public int TotalCharacters { get; set; }
    public int CachedCharacters { get; set; }
    public int BillableCharacters { get; set; }
    public decimal EstimatedCost { get; set; }
    public TimeSpan Duration { get; set; }
    public int EntriesTranslated { get; set; }
    public double CacheHitRate => TotalCharacters > 0
        ? (double)CachedCharacters / TotalCharacters
        : 0;
}

/// <summary>
/// Result of batch translation operation
/// </summary>
public class BatchTranslationResult
{
    public List<TranslationResult> Results { get; set; } = new();
    public int SuccessCount => Results.Count(r => r.Success);
    public int FailureCount => Results.Count(r => !r.Success);
    public int TotalCharacters => Results.Sum(r => r.TotalCharacters);
    public int TotalCachedCharacters => Results.Sum(r => r.CachedCharacters);
    public int TotalBillableCharacters => Results.Sum(r => r.BillableCharacters);
    public decimal TotalEstimatedCost => Results.Sum(r => r.EstimatedCost);
    public TimeSpan TotalDuration { get; set; }
}
```

### SubtitleDocument.cs

```csharp
using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models.Translation;

/// <summary>
/// Represents a parsed subtitle document
/// </summary>
public class SubtitleDocument
{
    public string Format { get; set; } = string.Empty;
    public string? Encoding { get; set; }
    public List<SubtitleEntry> Entries { get; set; } = new();
    public Dictionary<string, string> Metadata { get; set; } = new();

    /// <summary>
    /// Get total character count of all entries
    /// </summary>
    public int GetTotalCharacterCount()
    {
        return Entries.Sum(e => e.Text.Length);
    }

    /// <summary>
    /// Get unique text entries (for deduplication)
    /// </summary>
    public IEnumerable<string> GetUniqueTexts()
    {
        return Entries.Select(e => e.Text).Distinct();
    }
}

/// <summary>
/// Represents a single subtitle entry
/// </summary>
public class SubtitleEntry
{
    public int Index { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? Style { get; set; }
    public Dictionary<string, string> Properties { get; set; } = new();

    /// <summary>
    /// Duration of this subtitle entry
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// Check if entry contains dialogue (not metadata)
    /// </summary>
    public bool IsDialogue()
    {
        return !Text.StartsWith('[') || !Text.EndsWith(']');
    }
}
```

## Database Entities

### TranslationCache.cs

```csharp
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity for caching translations to minimize API costs
/// </summary>
[Table("TranslationCache")]
public class TranslationCache
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(10)]
    public required string SourceLanguage { get; set; }

    [Required]
    [MaxLength(10)]
    public required string TargetLanguage { get; set; }

    [Required]
    [MaxLength(64)]
    [Index(nameof(SourceTextHash), nameof(SourceLanguage), nameof(TargetLanguage), nameof(Provider), IsUnique = true)]
    public required string SourceTextHash { get; set; }

    [Required]
    public required string SourceText { get; set; }

    [Required]
    public required string TranslatedText { get; set; }

    public int CharacterCount { get; set; }

    [MaxLength(50)]
    public string Provider { get; set; } = "DeepL";

    [MaxLength(20)]
    public string? ProviderVersion { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

    public int AccessCount { get; set; } = 1;

    /// <summary>
    /// Additional metadata as JSON
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Update access tracking
    /// </summary>
    public void RecordAccess()
    {
        LastAccessedAt = DateTime.UtcNow;
        AccessCount++;
    }
}
```

### TranslationHistory.cs

```csharp
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity for tracking translation history
/// </summary>
[Table("TranslationHistory")]
public class TranslationHistory
{
    [Key]
    public int Id { get; set; }

    public int SubtitleFileId { get; set; }

    [ForeignKey(nameof(SubtitleFileId))]
    public SubtitleFile? SubtitleFile { get; set; }

    public int? ResultSubtitleFileId { get; set; }

    [ForeignKey(nameof(ResultSubtitleFileId))]
    public SubtitleFile? ResultSubtitleFile { get; set; }

    [Required]
    [MaxLength(10)]
    public required string SourceLanguage { get; set; }

    [Required]
    [MaxLength(10)]
    public required string TargetLanguage { get; set; }

    public int TotalCharacters { get; set; }

    public int CachedCharacters { get; set; }

    public int BillableCharacters { get; set; }

    [Column(TypeName = "decimal(10,4)")]
    public decimal EstimatedCost { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "pending";

    public string? ErrorMessage { get; set; }

    [MaxLength(500)]
    public string? ResultFilePath { get; set; }

    [MaxLength(50)]
    public string Provider { get; set; } = "DeepL";

    /// <summary>
    /// Additional metadata as JSON
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Mark translation as completed
    /// </summary>
    public void MarkCompleted(int? resultSubtitleFileId, string? resultFilePath)
    {
        Status = "completed";
        CompletedAt = DateTime.UtcNow;
        ResultSubtitleFileId = resultSubtitleFileId;
        ResultFilePath = resultFilePath;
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
}
```

## DeepL Provider Implementation

### DeepLTranslationProvider.cs

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MakeItOffline.Avalonia.Services.Translation;

/// <summary>
/// DeepL API translation provider implementation
/// </summary>
public class DeepLTranslationProvider : ITranslationProvider
{
    private readonly HttpClient _httpClient;
    private readonly DeepLConfiguration _config;
    private readonly ILogger<DeepLTranslationProvider>? _logger;
    private readonly SemaphoreSlim _rateLimiter;
    private List<TranslationLanguage>? _cachedLanguages;

    public string Name => "DeepL";

    public DeepLTranslationProvider(
        HttpClient httpClient,
        IOptions<DeepLConfiguration> config,
        ILogger<DeepLTranslationProvider>? logger = null)
    {
        _httpClient = httpClient;
        _config = config.Value;
        _logger = logger;
        _rateLimiter = new SemaphoreSlim(_config.MaxConcurrentRequests);

        // Configure HTTP client
        _httpClient.BaseAddress = new Uri(_config.BaseUrl);
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"DeepL-Auth-Key {_config.ApiKey}");
        _httpClient.Timeout = _config.Timeout;
    }

    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/v2/usage");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to check DeepL availability");
            return false;
        }
    }

    public async Task<string> TranslateTextAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var results = await TranslateBatchAsync(
            new[] { text },
            targetLanguage,
            sourceLanguage,
            cancellationToken);

        return results.FirstOrDefault() ?? string.Empty;
    }

    public async Task<IList<string>> TranslateBatchAsync(
        IList<string> texts,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        if (texts == null || texts.Count == 0)
            return new List<string>();

        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            var request = new DeepLTranslateRequest
            {
                Text = texts.ToArray(),
                TargetLang = targetLanguage.ToUpperInvariant(),
                SourceLang = sourceLanguage?.ToUpperInvariant(),
                PreserveFormatting = true,
                SplitSentences = "nonewlines"
            };

            _logger?.LogDebug("Translating {Count} texts to {Language}", texts.Count, targetLanguage);

            var response = await _httpClient.PostAsJsonAsync(
                "/v2/translate",
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new TranslationException($"DeepL API error: {response.StatusCode} - {error}");
            }

            var result = await response.Content.ReadFromJsonAsync<DeepLTranslateResponse>(
                cancellationToken: cancellationToken);

            if (result?.Translations == null)
                throw new TranslationException("No translations returned from DeepL");

            return result.Translations.Select(t => t.Text).ToList();
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    public async Task<IEnumerable<TranslationLanguage>> GetSupportedLanguagesAsync()
    {
        if (_cachedLanguages != null)
            return _cachedLanguages;

        try
        {
            var response = await _httpClient.GetAsync("/v2/languages?type=target");
            response.EnsureSuccessStatusCode();

            var languages = await response.Content.ReadFromJsonAsync<List<DeepLLanguage>>();

            _cachedLanguages = languages?.Select(l => new TranslationLanguage
            {
                Code = l.Language.ToLowerInvariant(),
                Name = l.Name,
                SupportsFormality = l.SupportsFormality ?? false
            }).ToList() ?? new List<TranslationLanguage>();

            return _cachedLanguages;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to get supported languages from DeepL");
            return new List<TranslationLanguage>();
        }
    }

    public async Task<ProviderUsageInfo> GetUsageInfoAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/v2/usage");
            response.EnsureSuccessStatusCode();

            var usage = await response.Content.ReadFromJsonAsync<DeepLUsageResponse>();

            return new ProviderUsageInfo
            {
                CharactersUsed = usage?.CharacterCount ?? 0,
                CharacterLimit = usage?.CharacterLimit ?? 0
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to get usage info from DeepL");
            return new ProviderUsageInfo();
        }
    }

    // DeepL API request/response models
    private class DeepLTranslateRequest
    {
        [JsonPropertyName("text")]
        public string[]? Text { get; set; }

        [JsonPropertyName("target_lang")]
        public string? TargetLang { get; set; }

        [JsonPropertyName("source_lang")]
        public string? SourceLang { get; set; }

        [JsonPropertyName("preserve_formatting")]
        public bool PreserveFormatting { get; set; }

        [JsonPropertyName("split_sentences")]
        public string? SplitSentences { get; set; }
    }

    private class DeepLTranslateResponse
    {
        [JsonPropertyName("translations")]
        public List<DeepLTranslation>? Translations { get; set; }
    }

    private class DeepLTranslation
    {
        [JsonPropertyName("detected_source_language")]
        public string? DetectedSourceLanguage { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    private class DeepLLanguage
    {
        [JsonPropertyName("language")]
        public string Language { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("supports_formality")]
        public bool? SupportsFormality { get; set; }
    }

    private class DeepLUsageResponse
    {
        [JsonPropertyName("character_count")]
        public long CharacterCount { get; set; }

        [JsonPropertyName("character_limit")]
        public long CharacterLimit { get; set; }
    }
}

/// <summary>
/// DeepL configuration options
/// </summary>
public class DeepLConfiguration
{
    public string ApiKey { get; set; } = string.Empty;
    public bool UseFreeApi { get; set; } = true;
    public string BaseUrl => UseFreeApi
        ? "https://api-free.deepl.com/v2"
        : "https://api.deepl.com/v2";
    public int MaxTextLength { get; set; } = 128000;
    public int MaxTextsPerRequest { get; set; } = 50;
    public int MaxConcurrentRequests { get; set; } = 5;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>
/// Translation exception
/// </summary>
public class TranslationException : Exception
{
    public string? ErrorCode { get; set; }

    public TranslationException(string message) : base(message)
    {
    }

    public TranslationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public TranslationException(string message, string errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }
}
```

## NuGet Dependencies

Add to MakeItOffline.Avalonia.csproj:

```xml
<ItemGroup>
  <!-- Existing packages... -->

  <!-- Translation Support -->
  <PackageReference Include="DeepL.net" Version="1.15.0" />

  <!-- Optional: Alternative providers -->
  <!-- <PackageReference Include="Google.Cloud.Translation.V2" Version="3.5.0" /> -->
  <!-- <PackageReference Include="Azure.AI.Translation.Text" Version="1.0.0" /> -->
</ItemGroup>
```

## Configuration

### appsettings.json Addition

```json
{
  "Translation": {
    "DefaultProvider": "DeepL",
    "DeepL": {
      "ApiKey": "",
      "UseFreeApi": true,
      "MaxConcurrentRequests": 5,
      "RequestTimeoutSeconds": 30,
      "MaxTextLength": 128000,
      "MaxTextsPerRequest": 50
    },
    "Cache": {
      "Enabled": true,
      "ExpirationDays": 365,
      "MaxSizeMB": 500,
      "CleanupIntervalHours": 24
    },
    "Defaults": {
      "SkipNonDialogue": true,
      "PreserveFormatting": true,
      "AutoDetectLanguage": true,
      "BatchSize": 50,
      "OutputFilePattern": "{video}.{lang}.srt",
      "OverwriteExisting": false
    },
    "Limits": {
      "CharacterWarningThreshold": 400000,
      "MaxFileSize": 5242880,
      "MaxEntriesPerFile": 10000
    }
  }
}
```

## Service Registration

### Program.cs Addition

```csharp
// In ConfigureServices method
services.Configure<DeepLConfiguration>(
    configuration.GetSection("Translation:DeepL"));

services.AddHttpClient<DeepLTranslationProvider>();
services.AddSingleton<ITranslationProvider, DeepLTranslationProvider>();
services.AddScoped<ITranslationService, TranslationService>();
services.AddScoped<ITranslationCacheRepository, TranslationCacheRepository>();
services.AddScoped<ITranslationHistoryRepository, TranslationHistoryRepository>();
services.AddSingleton<TranslationCacheService>();
services.AddSingleton<SubtitleParserFactory>();

// Register parsers
services.AddTransient<SrtSubtitleParser>();
services.AddTransient<VttSubtitleParser>();
```

## Migration for Database

### 20240115_AddTranslationTables.cs

```csharp
using Microsoft.EntityFrameworkCore.Migrations;

public partial class AddTranslationTables : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TranslationCache",
            columns: table => new
            {
                Id = table.Column<int>(nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                SourceLanguage = table.Column<string>(maxLength: 10, nullable: false),
                TargetLanguage = table.Column<string>(maxLength: 10, nullable: false),
                SourceTextHash = table.Column<string>(maxLength: 64, nullable: false),
                SourceText = table.Column<string>(nullable: false),
                TranslatedText = table.Column<string>(nullable: false),
                CharacterCount = table.Column<int>(nullable: false),
                Provider = table.Column<string>(maxLength: 50, nullable: false, defaultValue: "DeepL"),
                ProviderVersion = table.Column<string>(maxLength: 20, nullable: true),
                CreatedAt = table.Column<DateTime>(nullable: false),
                LastAccessedAt = table.Column<DateTime>(nullable: false),
                AccessCount = table.Column<int>(nullable: false, defaultValue: 1),
                Metadata = table.Column<string>(nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TranslationCache", x => x.Id);
                table.UniqueConstraint("AK_TranslationCache_Lookup",
                    x => new { x.SourceTextHash, x.SourceLanguage, x.TargetLanguage, x.Provider });
            });

        migrationBuilder.CreateTable(
            name: "TranslationHistory",
            columns: table => new
            {
                Id = table.Column<int>(nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                SubtitleFileId = table.Column<int>(nullable: false),
                ResultSubtitleFileId = table.Column<int>(nullable: true),
                SourceLanguage = table.Column<string>(maxLength: 10, nullable: false),
                TargetLanguage = table.Column<string>(maxLength: 10, nullable: false),
                TotalCharacters = table.Column<int>(nullable: false),
                CachedCharacters = table.Column<int>(nullable: false),
                BillableCharacters = table.Column<int>(nullable: false),
                EstimatedCost = table.Column<decimal>(type: "decimal(10,4)", nullable: false),
                StartedAt = table.Column<DateTime>(nullable: false),
                CompletedAt = table.Column<DateTime>(nullable: true),
                Status = table.Column<string>(maxLength: 20, nullable: false),
                ErrorMessage = table.Column<string>(nullable: true),
                ResultFilePath = table.Column<string>(maxLength: 500, nullable: true),
                Provider = table.Column<string>(maxLength: 50, nullable: false, defaultValue: "DeepL"),
                Metadata = table.Column<string>(nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TranslationHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_TranslationHistory_SubtitleFile_SubtitleFileId",
                    column: x => x.SubtitleFileId,
                    principalTable: "SubtitleFile",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_TranslationHistory_SubtitleFile_ResultSubtitleFileId",
                    column: x => x.ResultSubtitleFileId,
                    principalTable: "SubtitleFile",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TranslationCache_Lookup",
            table: "TranslationCache",
            columns: new[] { "SourceTextHash", "SourceLanguage", "TargetLanguage" });

        migrationBuilder.CreateIndex(
            name: "IX_TranslationCache_Access",
            table: "TranslationCache",
            column: "LastAccessedAt");

        migrationBuilder.CreateIndex(
            name: "IX_TranslationHistory_SubtitleFileId",
            table: "TranslationHistory",
            column: "SubtitleFileId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "TranslationHistory");
        migrationBuilder.DropTable(name: "TranslationCache");
    }
}
```