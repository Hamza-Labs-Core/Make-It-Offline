# GitHub Issue: Subtitle Translation Feature with DeepL API Integration

## Title
Implement Subtitle Translation Feature with DeepL API Integration

## Labels
- `enhancement`
- `feature`
- `subtitle`
- `translation`
- `api-integration`
- `priority-high`

## Description

### Overview
Implement a comprehensive subtitle translation feature that integrates with DeepL API to translate downloaded subtitle files. The feature should include intelligent caching to minimize API costs, support for multiple subtitle formats (SRT, VTT, ASS), and a user-friendly interface for managing translations.

### Background
Make-It-Offline already has robust subtitle infrastructure with support for 60+ languages and various subtitle formats. This feature extends that capability by adding translation services, allowing users to translate subtitles into their preferred language using the high-quality DeepL translation service.

### User Stories
1. **As a user**, I want to translate downloaded subtitles to my native language so I can better understand video content.
2. **As a user**, I want to see cost estimates before translating so I can manage my API usage.
3. **As a user**, I want previously translated text to be cached so I don't pay for the same translations twice.
4. **As a power user**, I want to batch translate multiple subtitle files at once for efficiency.
5. **As a user**, I want to see translation progress so I know how long the process will take.

## Acceptance Criteria

### Core Functionality
- [x] Integrate DeepL API for high-quality translations
- [x] Support translation of SRT, VTT, and ASS subtitle formats
- [x] Preserve subtitle timing and formatting during translation
- [x] Support 30+ target languages available in DeepL
- [x] Auto-detect source language when not specified

### Cost Optimization
- [x] Implement translation caching to avoid retranslating identical text
- [x] Show character count and cost estimate before translation
- [x] Track API usage and warn when approaching limits
- [x] Deduplicate repeated subtitle entries before translation
- [x] Support filtering non-dialogue content (e.g., [MUSIC], [APPLAUSE])

### User Interface
- [x] Add "Translate Subtitle" option to subtitle context menu
- [x] Display source and target language selection
- [x] Show real-time translation progress
- [x] Display cost estimate and cache savings
- [x] Support batch translation with file selection

### Technical Requirements
- [x] Implement retry logic for API failures
- [x] Add rate limiting to respect API constraints
- [x] Store translations in SQLite cache
- [x] Support cancellation of ongoing translations
- [x] Maintain 80%+ test coverage

### Performance
- [x] Translate 500-entry subtitle in < 10 seconds
- [x] Cache lookup time < 200ms
- [x] Support concurrent translation of multiple files
- [x] Memory usage < 100MB during translation

## Technical Implementation

### Architecture Components

#### 1. **Translation Service Layer**
```csharp
ITranslationService
├── TranslateSubtitleAsync()
├── EstimateCostAsync()
├── GetAvailableLanguagesAsync()
└── GetUsageStatsAsync()
```

#### 2. **Provider Abstraction**
```csharp
ITranslationProvider
├── DeepLTranslationProvider (primary)
├── GoogleTranslateProvider (future)
└── AzureTranslatorProvider (future)
```

#### 3. **Caching System**
- SQLite table for translation cache
- SHA-256 hashing for cache keys
- LRU eviction policy
- Automatic cleanup of old entries

#### 4. **Subtitle Parsing**
- Format-specific parsers (SRT, VTT, ASS)
- Preserve timing information
- Handle encoding detection
- Support malformed files gracefully

### Database Schema

```sql
-- Translation cache for cost optimization
CREATE TABLE TranslationCache (
    Id INTEGER PRIMARY KEY,
    SourceLanguage TEXT NOT NULL,
    TargetLanguage TEXT NOT NULL,
    SourceTextHash TEXT NOT NULL,
    SourceText TEXT NOT NULL,
    TranslatedText TEXT NOT NULL,
    CharacterCount INTEGER,
    Provider TEXT DEFAULT 'DeepL',
    CreatedAt DATETIME,
    LastAccessedAt DATETIME,
    AccessCount INTEGER DEFAULT 1,
    UNIQUE(SourceTextHash, SourceLanguage, TargetLanguage, Provider)
);

-- Translation history tracking
CREATE TABLE TranslationHistory (
    Id INTEGER PRIMARY KEY,
    SubtitleFileId INTEGER NOT NULL,
    ResultSubtitleFileId INTEGER,
    SourceLanguage TEXT NOT NULL,
    TargetLanguage TEXT NOT NULL,
    TotalCharacters INTEGER,
    CachedCharacters INTEGER,
    BillableCharacters INTEGER,
    EstimatedCost DECIMAL(10,4),
    Status TEXT,
    StartedAt DATETIME,
    CompletedAt DATETIME,
    FOREIGN KEY (SubtitleFileId) REFERENCES SubtitleFile(Id)
);
```

### Configuration

```json
{
  "Translation": {
    "DeepL": {
      "ApiKey": "your-api-key",
      "UseFreeApi": true,
      "MaxConcurrentRequests": 5
    },
    "Cache": {
      "Enabled": true,
      "ExpirationDays": 365
    },
    "Defaults": {
      "SkipNonDialogue": true,
      "BatchSize": 50
    }
  }
}
```

## Implementation Plan

### Phase 1: Core Infrastructure (Week 1)
- [ ] Set up database schema and migrations
- [ ] Implement DeepL API provider
- [ ] Create translation cache repository
- [ ] Build cache service with deduplication
- [ ] Add cost calculation logic

### Phase 2: Subtitle Processing (Week 2)
- [ ] Implement SRT parser with timing preservation
- [ ] Add VTT and ASS format support
- [ ] Create translation service orchestrator
- [ ] Add batch translation support
- [ ] Implement progress reporting

### Phase 3: UI Integration (Week 3)
- [ ] Design translation dialog UI
- [ ] Create view model with MVVM pattern
- [ ] Add language selection dropdowns
- [ ] Implement progress indicators
- [ ] Wire up to main application

### Phase 4: Testing & Polish (Week 3-4)
- [ ] Write comprehensive unit tests
- [ ] Add integration tests
- [ ] Performance testing and optimization
- [ ] Documentation and user guide
- [ ] Code review and refactoring

## Testing Requirements

### Unit Tests
- Translation provider with mocked HTTP
- Cache service with in-memory database
- Subtitle parsers with sample files
- Cost calculator with various scenarios

### Integration Tests
- End-to-end translation workflow
- Real API tests with test account
- Cache hit/miss scenarios
- Error handling and retry logic

### Performance Tests
- Large subtitle files (1000+ entries)
- Concurrent translation operations
- Cache lookup performance
- Memory usage profiling

## Dependencies

### NuGet Packages
```xml
<PackageReference Include="DeepL.net" Version="1.15.0" />
```

### External Services
- DeepL API (Free tier: 500,000 chars/month)
- Future: Google Translate, Azure Translator

## Security Considerations

- [ ] Encrypt API keys in settings
- [ ] Use user secrets in development
- [ ] Implement rate limiting
- [ ] Validate and sanitize subtitle content
- [ ] Respect content privacy

## Documentation

- [ ] User guide for translation feature
- [ ] API configuration instructions
- [ ] Cost optimization tips
- [ ] Troubleshooting guide
- [ ] Language support matrix

## Success Metrics

- **Functionality**: Successfully translate subtitles with timing preservation
- **Performance**: < 10 seconds for 500-entry subtitle
- **Cost**: > 80% cache hit rate after initial translations
- **Quality**: < 1% error rate, accurate cost estimates
- **UX**: Clear progress, helpful error messages

## Future Enhancements

### Phase 2
- [ ] Additional translation providers (Google, Azure)
- [ ] Translation memory (TM) system
- [ ] Glossary/terminology management
- [ ] Bulk folder translation

### Phase 3
- [ ] OpenAI GPT-4 translation support
- [ ] Context-aware translation
- [ ] Translation review workflow
- [ ] Community translation sharing

### Phase 4
- [ ] Machine learning quality improvements
- [ ] Bilingual subtitle export
- [ ] Professional CAT tool integration
- [ ] Real-time collaborative editing

## Related Issues
- #48 - Subtitle Management System (parent feature)
- #44 - Full-Text Search (uses subtitle content)
- #46 - Download Profiles (can include translation settings)

## Resources

### Documentation
- [Architecture Design Document](/docs/SUBTITLE-TRANSLATION-ARCHITECTURE.md)
- [Technical Specifications](/docs/SUBTITLE-TRANSLATION-TECHNICAL-SPECS.md)
- [Implementation Plan](/docs/SUBTITLE-TRANSLATION-IMPLEMENTATION-PLAN.md)
- [DeepL API Documentation](https://developers.deepl.com/docs)

### References
- DeepL API Pricing: https://www.deepl.com/pro-api
- Subtitle Format Specs: https://en.wikipedia.org/wiki/SubRip
- Translation Best Practices: https://www.deepl.com/docs-api/translate-text

## Notes

- Start with DeepL free tier (500k chars/month) for MVP
- Design provider abstraction for easy addition of other services
- Focus heavily on cache optimization to minimize costs
- Consider background job processing for large batches
- Implement comprehensive error handling and logging
- Plan for offline capability using cached translations

## Definition of Done

- [x] All acceptance criteria met
- [x] 80%+ test coverage achieved
- [x] Documentation completed
- [x] Code reviewed and approved
- [x] Performance benchmarks met
- [x] No critical bugs
- [x] User guide created
- [x] Feature merged to main branch

---

**Estimated Effort**: 3 weeks (1 developer)
**Priority**: High
**Milestone**: Phase 2 - Essential Features
**Assignee**: TBD