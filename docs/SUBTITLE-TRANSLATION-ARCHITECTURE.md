# Subtitle Translation Architecture

## Executive Summary

This document outlines the architecture for integrating DeepL API translation capabilities into Make-It-Offline's subtitle management system. The design focuses on cost optimization through intelligent caching, seamless integration with existing subtitle infrastructure, and a user-friendly translation workflow.

## System Architecture

### High-Level Architecture

```mermaid
graph TB
    subgraph "Presentation Layer"
        UI[Translation UI Component]
        VM[TranslationViewModel]
    end

    subgraph "Service Layer"
        TS[TranslationService]
        SS[SubtitleService]
        PS[SubtitleParserService]
    end

    subgraph "Integration Layer"
        DL[DeepLTranslationProvider]
        TC[TranslationCacheService]
    end

    subgraph "Data Layer"
        TR[TranslationRepository]
        SR[SubtitleRepository]
        DB[(SQLite Database)]
    end

    subgraph "External Services"
        DAPI[DeepL API]
    end

    UI --> VM
    VM --> TS
    TS --> SS
    TS --> PS
    TS --> DL
    TS --> TC
    DL --> DAPI
    TC --> TR
    TR --> DB
    SS --> SR
    SR --> DB

    style DAPI fill:#ff9999
    style DB fill:#99ccff
```

### Component Responsibilities

#### 1. **TranslationService** (Core Orchestrator)
- Coordinates translation workflow
- Manages translation queue and progress
- Implements retry logic and error handling
- Calculates translation costs
- Handles batch translation operations

#### 2. **DeepLTranslationProvider** (API Integration)
- Encapsulates DeepL API communication
- Manages API authentication
- Implements rate limiting
- Handles API-specific error codes
- Provides usage statistics

#### 3. **SubtitleParserService** (Format Handler)
- Parses SRT, VTT, ASS subtitle formats
- Extracts translatable text
- Preserves timing and formatting
- Reconstructs subtitle files post-translation
- Handles encoding detection

#### 4. **TranslationCacheService** (Cost Optimization)
- Implements intelligent caching strategy
- Manages cache invalidation
- Provides cache hit statistics
- Handles partial cache matches

#### 5. **TranslationRepository** (Data Persistence)
- Stores translation cache entries
- Tracks translation history
- Manages translation metadata
- Provides query capabilities

## Data Flow

### Translation Request Flow

```mermaid
sequenceDiagram
    participant User
    participant UI
    participant TranslationService
    participant CacheService
    participant Parser
    participant DeepL
    participant Database

    User->>UI: Select subtitle for translation
    UI->>TranslationService: Request translation
    TranslationService->>Parser: Parse subtitle file
    Parser-->>TranslationService: Return subtitle entries

    loop For each subtitle entry
        TranslationService->>CacheService: Check cache
        alt Cache hit
            CacheService-->>TranslationService: Return cached translation
        else Cache miss
            TranslationService->>DeepL: Translate text
            DeepL-->>TranslationService: Return translation
            TranslationService->>CacheService: Store in cache
            CacheService->>Database: Persist translation
        end
    end

    TranslationService->>Parser: Reconstruct subtitle
    Parser-->>TranslationService: Return translated subtitle
    TranslationService->>Database: Save subtitle file
    TranslationService-->>UI: Translation complete
    UI-->>User: Display result
```

## Database Schema

### Translation Cache Table

```sql
CREATE TABLE TranslationCache (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SourceLanguage TEXT NOT NULL,
    TargetLanguage TEXT NOT NULL,
    SourceTextHash TEXT NOT NULL,
    SourceText TEXT NOT NULL,
    TranslatedText TEXT NOT NULL,
    CharacterCount INTEGER NOT NULL,
    Provider TEXT NOT NULL DEFAULT 'DeepL',
    ProviderVersion TEXT,
    CreatedAt DATETIME NOT NULL,
    LastAccessedAt DATETIME NOT NULL,
    AccessCount INTEGER DEFAULT 1,
    Metadata TEXT,

    -- Index for fast lookups
    UNIQUE(SourceTextHash, SourceLanguage, TargetLanguage, Provider)
);

CREATE INDEX idx_translation_cache_lookup
    ON TranslationCache(SourceTextHash, SourceLanguage, TargetLanguage);
CREATE INDEX idx_translation_cache_access
    ON TranslationCache(LastAccessedAt);
```

### Translation History Table

```sql
CREATE TABLE TranslationHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SubtitleFileId INTEGER NOT NULL,
    SourceLanguage TEXT NOT NULL,
    TargetLanguage TEXT NOT NULL,
    TotalCharacters INTEGER NOT NULL,
    CachedCharacters INTEGER NOT NULL,
    BilledCharacters INTEGER NOT NULL,
    EstimatedCost DECIMAL(10,4),
    StartedAt DATETIME NOT NULL,
    CompletedAt DATETIME,
    Status TEXT NOT NULL, -- 'pending', 'in_progress', 'completed', 'failed'
    ErrorMessage TEXT,
    ResultFilePath TEXT,

    FOREIGN KEY (SubtitleFileId) REFERENCES SubtitleFile(Id)
);
```

### Translation Settings Extension

```sql
-- Add to existing AppSettings JSON
{
    "Translation": {
        "DeepLApiKey": "encrypted_api_key",
        "EnableCache": true,
        "CacheExpirationDays": 365,
        "MaxBatchSize": 50,
        "RetryAttempts": 3,
        "RetryDelayMs": 1000,
        "CharacterCountWarningThreshold": 400000,
        "PreferredProvider": "DeepL",
        "AutoDetectSourceLanguage": true
    }
}
```

## Interface Definitions

### ITranslationService

```csharp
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
    /// Batch translate multiple subtitle files
    /// </summary>
    Task<BatchTranslationResult> TranslateSubtitleBatchAsync(
        IEnumerable<int> subtitleFileIds,
        string targetLanguage,
        TranslationOptions? options = null,
        IProgress<BatchTranslationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estimate translation cost before executing
    /// </summary>
    Task<TranslationCostEstimate> EstimateCostAsync(
        int subtitleFileId,
        string targetLanguage);

    /// <summary>
    /// Get available target languages for a source language
    /// </summary>
    Task<IEnumerable<TranslationLanguage>> GetAvailableLanguagesAsync(
        string? sourceLanguage = null);

    /// <summary>
    /// Get translation history for a video
    /// </summary>
    Task<IEnumerable<TranslationHistory>> GetTranslationHistoryAsync(int videoId);

    /// <summary>
    /// Get current API usage statistics
    /// </summary>
    Task<TranslationUsageStats> GetUsageStatsAsync();
}
```

### ITranslationProvider

```csharp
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
    /// Translate text
    /// </summary>
    Task<string> TranslateTextAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Translate multiple texts in batch
    /// </summary>
    Task<IList<string>> TranslateBatchAsync(
        IList<string> texts,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supported languages
    /// </summary>
    Task<IEnumerable<TranslationLanguage>> GetSupportedLanguagesAsync();

    /// <summary>
    /// Get current usage and limits
    /// </summary>
    Task<ProviderUsageInfo> GetUsageInfoAsync();
}
```

### ISubtitleParser

```csharp
public interface ISubtitleParser
{
    /// <summary>
    /// Check if parser supports the format
    /// </summary>
    bool SupportsFormat(string format);

    /// <summary>
    /// Parse subtitle file into entries
    /// </summary>
    Task<SubtitleDocument> ParseAsync(string filePath);

    /// <summary>
    /// Write subtitle document back to file
    /// </summary>
    Task WriteAsync(SubtitleDocument document, string filePath);
}

public class SubtitleDocument
{
    public string Format { get; set; }
    public string? Encoding { get; set; }
    public List<SubtitleEntry> Entries { get; set; } = new();
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class SubtitleEntry
{
    public int Index { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Text { get; set; }
    public string? Style { get; set; }
    public Dictionary<string, string> Properties { get; set; } = new();
}
```

### ITranslationCacheRepository

```csharp
public interface ITranslationCacheRepository
{
    /// <summary>
    /// Get cached translation
    /// </summary>
    Task<TranslationCacheEntry?> GetCachedTranslationAsync(
        string sourceTextHash,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL");

    /// <summary>
    /// Store translation in cache
    /// </summary>
    Task<TranslationCacheEntry> CacheTranslationAsync(
        string sourceText,
        string translatedText,
        string sourceLanguage,
        string targetLanguage,
        int characterCount,
        string provider = "DeepL");

    /// <summary>
    /// Get batch of cached translations
    /// </summary>
    Task<IDictionary<string, TranslationCacheEntry>> GetCachedTranslationBatchAsync(
        IEnumerable<string> sourceTextHashes,
        string sourceLanguage,
        string targetLanguage,
        string provider = "DeepL");

    /// <summary>
    /// Clean up old cache entries
    /// </summary>
    Task<int> CleanupOldEntriesAsync(DateTime olderThan);

    /// <summary>
    /// Get cache statistics
    /// </summary>
    Task<CacheStatistics> GetStatisticsAsync();
}
```

## DeepL API Integration

### Configuration

```csharp
public class DeepLConfiguration
{
    public string ApiKey { get; set; }
    public bool UseFreeApi { get; set; }
    public string BaseUrl => UseFreeApi
        ? "https://api-free.deepl.com/v2"
        : "https://api.deepl.com/v2";
    public int MaxTextLength { get; set; } = 128000; // 128KB limit
    public int MaxTextsPerRequest { get; set; } = 50;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
```

### Implementation Pattern

```csharp
public class DeepLTranslationProvider : ITranslationProvider
{
    private readonly HttpClient _httpClient;
    private readonly DeepLConfiguration _config;
    private readonly ILogger<DeepLTranslationProvider> _logger;
    private readonly SemaphoreSlim _rateLimiter;

    public DeepLTranslationProvider(
        HttpClient httpClient,
        IOptions<DeepLConfiguration> config,
        ILogger<DeepLTranslationProvider> logger)
    {
        _httpClient = httpClient;
        _config = config.Value;
        _logger = logger;
        _rateLimiter = new SemaphoreSlim(5, 5); // Max 5 concurrent requests

        _httpClient.DefaultRequestHeaders.Add(
            "Authorization",
            $"DeepL-Auth-Key {_config.ApiKey}");
    }

    public async Task<string> TranslateTextAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        await _rateLimiter.WaitAsync(cancellationToken);
        try
        {
            var request = new
            {
                text = new[] { text },
                target_lang = targetLanguage.ToUpperInvariant(),
                source_lang = sourceLanguage?.ToUpperInvariant(),
                preserve_formatting = true,
                split_sentences = "nonewlines"
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"{_config.BaseUrl}/translate",
                request,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<DeepLResponse>(
                cancellationToken: cancellationToken);

            return result?.Translations?.FirstOrDefault()?.Text
                ?? throw new TranslationException("No translation returned");
        }
        finally
        {
            _rateLimiter.Release();
        }
    }
}
```

## Subtitle Format Handling

### SRT Parser Implementation

```csharp
public class SrtSubtitleParser : ISubtitleParser
{
    private static readonly Regex TimePattern = new(
        @"(\d{2}):(\d{2}):(\d{2}),(\d{3})\s*-->\s*(\d{2}):(\d{2}):(\d{2}),(\d{3})",
        RegexOptions.Compiled);

    public async Task<SubtitleDocument> ParseAsync(string filePath)
    {
        var lines = await File.ReadAllLinesAsync(filePath);
        var document = new SubtitleDocument { Format = "srt" };
        var entries = new List<SubtitleEntry>();

        for (int i = 0; i < lines.Length; i++)
        {
            // Skip empty lines
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;

            // Parse index
            if (!int.TryParse(lines[i], out var index))
                continue;

            // Parse timing
            if (++i >= lines.Length)
                break;

            var timeMatch = TimePattern.Match(lines[i]);
            if (!timeMatch.Success)
                continue;

            var startTime = ParseTime(timeMatch, 1);
            var endTime = ParseTime(timeMatch, 5);

            // Parse text (can be multiple lines)
            var textLines = new List<string>();
            while (++i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
            {
                textLines.Add(lines[i]);
            }

            entries.Add(new SubtitleEntry
            {
                Index = index,
                StartTime = startTime,
                EndTime = endTime,
                Text = string.Join("\n", textLines)
            });
        }

        document.Entries = entries;
        return document;
    }

    public async Task WriteAsync(SubtitleDocument document, string filePath)
    {
        var lines = new List<string>();

        foreach (var entry in document.Entries)
        {
            lines.Add(entry.Index.ToString());
            lines.Add($"{FormatTime(entry.StartTime)} --> {FormatTime(entry.EndTime)}");
            lines.Add(entry.Text);
            lines.Add(string.Empty);
        }

        await File.WriteAllLinesAsync(filePath, lines);
    }

    private TimeSpan ParseTime(Match match, int startGroup)
    {
        return new TimeSpan(
            0,
            int.Parse(match.Groups[startGroup].Value),
            int.Parse(match.Groups[startGroup + 1].Value),
            int.Parse(match.Groups[startGroup + 2].Value),
            int.Parse(match.Groups[startGroup + 3].Value));
    }

    private string FormatTime(TimeSpan time)
    {
        return $"{time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2},{time.Milliseconds:D3}";
    }
}
```

## Cost Optimization Strategies

### 1. **Intelligent Caching**
- Cache translations at the subtitle entry level
- Use SHA-256 hash of source text for cache keys
- Implement LRU eviction policy for cache management
- Store cache in local SQLite for persistence

### 2. **Batch Processing**
- Group subtitle entries for batch translation (max 50 texts)
- Reduces API calls and improves performance
- Maintains context for better translation quality

### 3. **Deduplication**
- Identify duplicate subtitle entries before translation
- Common in repeated dialogue or music lyrics
- Can reduce character count by 10-30%

### 4. **Smart Text Extraction**
- Skip non-dialogue content (e.g., [MUSIC], [APPLAUSE])
- Optional filtering of hearing-impaired annotations
- Preserve only translatable content

### 5. **Character Count Estimation**

```csharp
public class TranslationCostCalculator
{
    private const decimal FreeCharacterLimit = 500_000;
    private const decimal CostPer1MCharacters = 20.00m; // USD

    public TranslationCostEstimate EstimateCost(
        SubtitleDocument document,
        IDictionary<string, TranslationCacheEntry> cachedEntries)
    {
        var totalCharacters = 0;
        var cachedCharacters = 0;
        var uniqueTexts = new HashSet<string>();

        foreach (var entry in document.Entries)
        {
            var textHash = ComputeHash(entry.Text);

            // Skip duplicates
            if (uniqueTexts.Contains(textHash))
                continue;

            uniqueTexts.Add(textHash);

            var charCount = entry.Text.Length;
            totalCharacters += charCount;

            if (cachedEntries.ContainsKey(textHash))
                cachedCharacters += charCount;
        }

        var billableCharacters = totalCharacters - cachedCharacters;
        var estimatedCost = CalculateCost(billableCharacters);

        return new TranslationCostEstimate
        {
            TotalCharacters = totalCharacters,
            CachedCharacters = cachedCharacters,
            BillableCharacters = billableCharacters,
            EstimatedCost = estimatedCost,
            CacheSavings = CalculateCost(cachedCharacters)
        };
    }

    private decimal CalculateCost(int characters)
    {
        if (characters <= FreeCharacterLimit)
            return 0;

        return (characters / 1_000_000m) * CostPer1MCharacters;
    }
}
```

## Error Handling

### Retry Strategy

```csharp
public class TranslationRetryPolicy
{
    private static readonly int[] RetryDelays = { 1000, 2000, 5000 }; // ms

    public async Task<T> ExecuteAsync<T>(
        Func<Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        Exception? lastException = null;

        for (int attempt = 0; attempt <= RetryDelays.Length; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (HttpRequestException ex) when (IsRetryable(ex))
            {
                lastException = ex;

                if (attempt < RetryDelays.Length)
                {
                    await Task.Delay(RetryDelays[attempt], cancellationToken);
                }
            }
            catch (DeepLException ex) when (IsRetryable(ex))
            {
                lastException = ex;

                if (attempt < RetryDelays.Length)
                {
                    await Task.Delay(RetryDelays[attempt], cancellationToken);
                }
            }
        }

        throw new TranslationException(
            "Translation failed after multiple attempts",
            lastException);
    }

    private bool IsRetryable(Exception ex)
    {
        return ex switch
        {
            HttpRequestException httpEx => httpEx.StatusCode is
                HttpStatusCode.TooManyRequests or
                HttpStatusCode.ServiceUnavailable or
                HttpStatusCode.GatewayTimeout,
            DeepLException deepLEx => deepLEx.ErrorCode is
                "429" or // Rate limit
                "503" or // Service unavailable
                "504",   // Gateway timeout
            _ => false
        };
    }
}
```

### Error Codes

| Code | Description | Action |
|------|------------|--------|
| 400 | Bad request | Log error, don't retry |
| 403 | Invalid API key | Alert user, disable service |
| 413 | Text too large | Split text and retry |
| 429 | Rate limit exceeded | Retry with exponential backoff |
| 456 | Quota exceeded | Alert user, disable until reset |
| 500 | Internal server error | Retry with backoff |
| 503 | Service unavailable | Retry with backoff |

## User Interface Design

### Translation Dialog

```xml
<Window Title="Translate Subtitle">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>

        <!-- Source Info -->
        <GroupBox Grid.Row="0" Header="Source Subtitle">
            <StackPanel>
                <TextBlock Text="{Binding SourceFileName}"/>
                <TextBlock Text="{Binding SourceLanguageName}"/>
                <TextBlock Text="{Binding EntryCount, StringFormat='Entries: {0}'}"/>
            </StackPanel>
        </GroupBox>

        <!-- Target Language Selection -->
        <GroupBox Grid.Row="1" Header="Translation Settings">
            <StackPanel>
                <ComboBox ItemsSource="{Binding AvailableLanguages}"
                          SelectedItem="{Binding TargetLanguage}"
                          DisplayMemberPath="Name"/>
                <CheckBox Content="Skip non-dialogue content"
                          IsChecked="{Binding SkipNonDialogue}"/>
                <CheckBox Content="Preserve formatting tags"
                          IsChecked="{Binding PreserveFormatting}"/>
            </StackPanel>
        </GroupBox>

        <!-- Cost Estimate -->
        <GroupBox Grid.Row="2" Header="Cost Estimate">
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition/>
                    <ColumnDefinition/>
                </Grid.ColumnDefinitions>
                <StackPanel Grid.Column="0">
                    <TextBlock Text="{Binding TotalCharacters, StringFormat='Total: {0:N0} chars'}"/>
                    <TextBlock Text="{Binding CachedCharacters, StringFormat='Cached: {0:N0} chars'}"/>
                    <TextBlock Text="{Binding BillableCharacters, StringFormat='Billable: {0:N0} chars'}"/>
                </StackPanel>
                <StackPanel Grid.Column="1">
                    <TextBlock Text="{Binding EstimatedCost, StringFormat='Cost: ${0:F2}'}"/>
                    <TextBlock Text="{Binding CacheSavings, StringFormat='Saved: ${0:F2}'}"
                               Foreground="Green"/>
                    <TextBlock Text="{Binding RemainingQuota, StringFormat='Quota: {0:N0} chars'}"/>
                </StackPanel>
            </Grid>
        </GroupBox>

        <!-- Progress -->
        <GroupBox Grid.Row="3" Header="Progress"
                  Visibility="{Binding IsTranslating, Converter={StaticResource BoolToVisibility}}">
            <StackPanel>
                <ProgressBar Value="{Binding Progress}" Maximum="100"/>
                <TextBlock Text="{Binding ProgressText}"/>
                <TextBlock Text="{Binding CurrentEntry}"/>
                <ListBox ItemsSource="{Binding LogMessages}"
                         ScrollViewer.VerticalScrollBarVisibility="Auto"/>
            </StackPanel>
        </GroupBox>

        <!-- Actions -->
        <StackPanel Grid.Row="4" Orientation="Horizontal" HorizontalAlignment="Right">
            <Button Content="Estimate" Command="{Binding EstimateCommand}"/>
            <Button Content="Translate" Command="{Binding TranslateCommand}"/>
            <Button Content="Cancel" Command="{Binding CancelCommand}"/>
        </StackPanel>
    </Grid>
</Window>
```

## Testing Strategy

### Unit Tests

```csharp
[TestClass]
public class TranslationServiceTests
{
    [TestMethod]
    public async Task TranslateSubtitle_WithCache_MinimizesBilling()
    {
        // Arrange
        var mockCache = new Mock<ITranslationCacheRepository>();
        var mockProvider = new Mock<ITranslationProvider>();
        var service = new TranslationService(mockCache.Object, mockProvider.Object);

        // Setup cache to return some translations
        mockCache.Setup(x => x.GetCachedTranslationBatchAsync(
            It.IsAny<IEnumerable<string>>(),
            "en", "es", "DeepL"))
            .ReturnsAsync(GetMockedCacheEntries());

        // Act
        var result = await service.TranslateSubtitleAsync(1, "es");

        // Assert
        Assert.IsTrue(result.CachedCharacters > 0);
        Assert.IsTrue(result.BillableCharacters < result.TotalCharacters);
        mockProvider.Verify(x => x.TranslateBatchAsync(
            It.IsAny<IList<string>>(),
            "es",
            It.IsAny<string>()),
            Times.Once());
    }

    [TestMethod]
    public async Task EstimateCost_CalculatesCorrectly()
    {
        // Arrange
        var calculator = new TranslationCostCalculator();
        var document = CreateTestDocument(10000); // 10k characters

        // Act
        var estimate = calculator.EstimateCost(document, new Dictionary<string, TranslationCacheEntry>());

        // Assert
        Assert.AreEqual(10000, estimate.TotalCharacters);
        Assert.AreEqual(0, estimate.CachedCharacters);
        Assert.AreEqual(0m, estimate.EstimatedCost); // Under free limit
    }
}
```

### Integration Tests

```csharp
[TestClass]
[TestCategory("Integration")]
public class DeepLIntegrationTests
{
    [TestMethod]
    public async Task DeepLProvider_TranslatesText_Successfully()
    {
        // Arrange
        var provider = new DeepLTranslationProvider(
            new HttpClient(),
            Options.Create(new DeepLConfiguration { ApiKey = GetTestApiKey() }),
            new NullLogger<DeepLTranslationProvider>());

        // Act
        var result = await provider.TranslateTextAsync(
            "Hello, world!",
            "es",
            "en");

        // Assert
        Assert.AreEqual("¡Hola, mundo!", result);
    }
}
```

### Performance Tests

```csharp
[TestClass]
[TestCategory("Performance")]
public class TranslationPerformanceTests
{
    [TestMethod]
    public async Task BatchTranslation_ProcessesLargeSubtitle_Within10Seconds()
    {
        // Arrange
        var service = CreateServiceWithMocks();
        var largeSubtitle = CreateLargeSubtitle(1000); // 1000 entries

        // Act
        var sw = Stopwatch.StartNew();
        await service.TranslateSubtitleAsync(largeSubtitle.Id, "es");
        sw.Stop();

        // Assert
        Assert.IsTrue(sw.Elapsed < TimeSpan.FromSeconds(10));
    }
}
```

## Implementation Checklist

### Phase 1: Core Infrastructure (Week 1)
- [ ] Create database migrations for translation tables
- [ ] Implement `ITranslationProvider` interface
- [ ] Create `DeepLTranslationProvider` implementation
- [ ] Add DeepL API key to settings
- [ ] Implement basic error handling

### Phase 2: Caching System (Week 1)
- [ ] Implement `TranslationCacheRepository`
- [ ] Create `TranslationCacheService`
- [ ] Add cache hit rate metrics
- [ ] Implement cache cleanup job

### Phase 3: Subtitle Parsing (Week 2)
- [ ] Implement `SrtSubtitleParser`
- [ ] Implement `VttSubtitleParser`
- [ ] Create `SubtitleParserService`
- [ ] Add encoding detection

### Phase 4: Translation Service (Week 2)
- [ ] Implement `TranslationService`
- [ ] Add batch translation support
- [ ] Implement cost estimation
- [ ] Add progress reporting

### Phase 5: UI Integration (Week 3)
- [ ] Create `TranslationViewModel`
- [ ] Design translation dialog
- [ ] Add progress indicators
- [ ] Implement cancellation

### Phase 6: Testing & Optimization (Week 3)
- [ ] Write unit tests (80% coverage)
- [ ] Add integration tests
- [ ] Performance optimization
- [ ] Documentation

## Configuration Examples

### appsettings.json

```json
{
  "Translation": {
    "DeepL": {
      "ApiKey": "your-api-key-here",
      "UseFreeApi": true,
      "MaxConcurrentRequests": 5,
      "RequestTimeoutSeconds": 30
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
      "BatchSize": 50
    },
    "Limits": {
      "CharacterWarningThreshold": 400000,
      "MaxFileSize": 5242880,
      "MaxEntriesPerFile": 10000
    }
  }
}
```

## Monitoring & Observability

### Metrics to Track

1. **Translation Metrics**
   - Total translations performed
   - Average translation time
   - Character count per translation
   - Cache hit rate

2. **Cost Metrics**
   - Total characters translated
   - Billable characters
   - Estimated cost per day/month
   - Remaining quota

3. **Performance Metrics**
   - API response time
   - Queue processing time
   - Batch size efficiency
   - Error rate

4. **Cache Metrics**
   - Cache size
   - Hit/miss ratio
   - Eviction rate
   - Average entry age

### Logging

```csharp
public class TranslationService
{
    private void LogTranslationMetrics(TranslationResult result)
    {
        _logger.LogInformation("Translation completed: " +
            "SubtitleId={SubtitleId}, " +
            "Language={TargetLanguage}, " +
            "TotalChars={TotalCharacters}, " +
            "CachedChars={CachedCharacters}, " +
            "BilledChars={BillableCharacters}, " +
            "Duration={Duration}ms, " +
            "CacheHitRate={CacheHitRate}%",
            result.SubtitleFileId,
            result.TargetLanguage,
            result.TotalCharacters,
            result.CachedCharacters,
            result.BillableCharacters,
            result.Duration.TotalMilliseconds,
            result.CacheHitRate * 100);
    }
}
```

## Security Considerations

1. **API Key Storage**
   - Store encrypted in settings
   - Use user secrets in development
   - Never commit to source control

2. **Rate Limiting**
   - Implement client-side rate limiting
   - Respect DeepL API limits
   - Queue requests appropriately

3. **Data Privacy**
   - Cache translations locally only
   - No sharing between users
   - Respect content sensitivity

4. **Input Validation**
   - Validate subtitle formats
   - Check file sizes
   - Sanitize text content

## Future Enhancements

1. **Multiple Provider Support**
   - Google Translate API
   - Azure Translator
   - Amazon Translate
   - OpenAI GPT-4

2. **Advanced Features**
   - Translation memory (TM) system
   - Glossary/terminology management
   - Context-aware translation
   - Machine learning for quality improvement

3. **Collaboration Features**
   - Translation review workflow
   - Community translations
   - Translation voting/rating
   - Crowdsourced improvements

4. **Export Options**
   - Bilingual subtitles
   - Side-by-side comparison
   - Translation reports
   - Professional subtitle formats

## Conclusion

This architecture provides a robust, scalable, and cost-effective solution for subtitle translation in Make-It-Offline. The design emphasizes:

- **Cost optimization** through intelligent caching
- **Seamless integration** with existing subtitle infrastructure
- **User-friendly** translation workflow
- **Extensible architecture** for future providers
- **Production-ready** error handling and monitoring

The implementation follows SOLID principles and maintains consistency with the existing codebase patterns while introducing minimal complexity.