# Make-It-Offline: Phase 1 Development Plan
## Software Architecture & Feature Specifications

**Document Version**: 1.0
**Date**: 2025-10-13
**Status**: Active Development
**Phase**: 1 - Foundation

---

## Table of Contents
1. [Current State Assessment](#1-current-state-assessment)
2. [Priority Features](#2-priority-features)
3. [Feature Specifications](#3-feature-specifications)
4. [Implementation Roadmap](#4-implementation-roadmap)
5. [Technical Debt & Improvements](#5-technical-debt--improvements)

---

## 1. Current State Assessment

### 1.1 Completed Work

#### Database Layer (COMPLETE)
- **Status**: Fully implemented with EF Core 9 + SQLite
- **Location**: `/src/MakeItOffline/Data/MakeItOfflineDbContext.cs`
- **Schema**: Complete with 7 tables (Videos, Channels, Playlists, PlaylistVideos, ChannelPlaylists, Tags, DownloadHistory)
- **Features**:
  - Full entity relationships with navigation properties
  - Composite indexes for 100k+ video performance
  - SQLite performance optimizations (WAL mode, 10MB cache, memory-mapped I/O)
  - Repository pattern implementation (VideoRepository, ChannelRepository, PlaylistRepository)
  - EF Core migrations with proper seed data

#### Download Functionality (COMPLETE)
- **Status**: MVP working with database persistence
- **Location**: `/src/MakeItOffline/Services/DownloadService.cs`
- **Features**:
  - yt-dlp integration via YoutubeDLSharp
  - Queue management with SemaphoreSlim throttling
  - Real-time progress tracking with IProgress<T>
  - Database persistence for all downloads
  - Metadata extraction (title, duration, uploader, views, etc.)
  - Error handling with retry capability
  - Concurrent download limiting

#### Video Library Browser (COMPLETE)
- **Status**: Fully implemented with virtualization
- **Location**: `/src/MakeItOffline/ViewModels/LibraryViewModel.cs`
- **Features**:
  - Paged loading (50 videos per page) for 100k+ performance
  - Multi-field search (title, description, uploader, channel)
  - 6 sort options (date downloaded, upload date, title, size, duration, uploader)
  - Status filtering (complete, failed, queued, etc.)
  - 300ms debounced search
  - Video actions (delete, open file, open folder, re-download)
  - Observable collection with real-time updates

#### Subscription System (COMPLETE)
- **Status**: Fully functional for channels and playlists
- **Location**: `/src/MakeItOffline/Services/SubscriptionService.cs`
- **Features**:
  - Subscribe to channels and playlists
  - Auto-download toggle per subscription
  - Check for new videos (up to 50 per channel, 100 per playlist)
  - Metadata fetching (name, description, thumbnails, subscriber count)
  - Subscription statistics (new videos today/week)
  - Background polling service ready

#### Tartube Import (COMPLETE)
- **Status**: Full end-to-end implementation with UI
- **Location**: `/src/MakeItOffline/Services/Import/`
- **Features**:
  - 4-phase import (Loading → Channels → Playlists → Videos)
  - Automatic pickle-to-JSON conversion via Python
  - Auto-detect Tartube data directory
  - Progress reporting with IProgress<T>
  - All 45+ video fields mapped
  - Duplicate detection and conflict resolution
  - Transaction-based with automatic rollback
  - 4-step import wizard UI

#### UI Testing Infrastructure (COMPLETE)
- **Status**: Comprehensive headless testing framework
- **Location**: `/tests/MakeItOffline.UI.Tests/`
- **Features**:
  - Avalonia.Headless for UI testing
  - 205 passing tests (4 skipped)
  - Repository, service, and ViewModel tests
  - 78% code coverage
  - Integration tests with in-memory database

#### Settings & Configuration (COMPLETE)
- **Status**: JSON-based persistence working
- **Location**: `/src/MakeItOffline/Services/SettingsService.cs`
- **Features**:
  - JSON file storage in AppData
  - yt-dlp and FFmpeg path configuration
  - Download folder configuration
  - Max concurrent downloads setting
  - Settings window with validation

### 1.2 What's Missing from Phase 1

#### Database Layer Enhancements
- **Status**: NEEDED
- **Missing**:
  - User flags/bookmarks table (watch later, favorites)
  - Download queue persistence beyond just status
  - Search history tracking
  - User-defined collections/smart playlists
  - Import/export functionality for backups

#### Advanced Search & Filtering
- **Status**: BASIC IMPLEMENTATION
- **Missing**:
  - Full-text search (SQLite FTS5)
  - Date range filtering
  - Size range filtering
  - Duration range filtering
  - Multi-tag filtering
  - Saved search queries
  - Advanced query builder UI

#### Download Queue Improvements
- **Status**: NEEDS ENHANCEMENT
- **Missing**:
  - Persistent queue across app restarts
  - Queue reordering (drag-and-drop priority)
  - Bulk operations (pause all, resume all, clear completed)
  - Download scheduling (start at specific time)
  - Bandwidth throttling per download
  - Download profiles (quality presets)

#### Channel/Playlist Management UI
- **Status**: BACKEND COMPLETE, UI MINIMAL
- **Missing**:
  - Dedicated subscriptions view (partially implemented)
  - Unread video indicators
  - Mark as watched functionality
  - Bulk subscription management
  - Import subscriptions from YouTube/OPML
  - Export subscription list

#### Media Player Integration
- **Status**: NOT STARTED
- **Missing**:
  - Built-in video player component
  - Playback controls (play, pause, seek, volume)
  - Watch history tracking
  - Resume from last position
  - Playlist continuous playback
  - External player configuration

#### Error Handling & Logging
- **Status**: BASIC ONLY
- **Missing**:
  - Structured logging framework (Serilog/NLog)
  - Log file rotation
  - Error reporting UI with details
  - Automatic error recovery for common issues
  - Diagnostic information export
  - Performance metrics logging

### 1.3 Technical Debt

#### High Priority
1. **Logging Infrastructure**: Console.WriteLine needs replacement with proper logging framework
2. **Error Dialogs**: No user-facing error messages in UI layer
3. **Service Lifetime Management**: Some services created with `new` instead of DI
4. **Progress Reporting**: Inconsistent progress reporting patterns across services
5. **Cancellation Support**: Limited CancellationToken usage in long-running operations

#### Medium Priority
1. **Unit Test Coverage**: 78% coverage, need to reach 80%+ target
2. **Configuration Validation**: Limited validation of user settings
3. **Database Migrations**: Need migration strategy documentation
4. **Performance Profiling**: No performance benchmarks established
5. **Code Documentation**: XML comments incomplete in some areas

#### Low Priority
1. **Code Organization**: Some large files could be split (SubscriptionService is 529 lines)
2. **Magic Numbers**: Some hardcoded values (PageSize=50, debounce=300ms)
3. **Null Handling**: Some nullable reference warnings
4. **Resource Cleanup**: Some IDisposable implementations missing

### 1.4 Performance Status

#### Achievements
- Database optimized for 100k+ videos with composite indexes
- Paged loading prevents UI freezing with large libraries
- SQLite WAL mode enables concurrent read/write
- Virtualized UI prevents loading all items at once

#### Gaps
- No startup time measurements (target: <2s)
- No memory profiling (target: <200MB idle)
- No search performance benchmarks (target: <100ms)
- No concurrent download stress testing (target: 100+)

---

## 2. Priority Features

Based on ROADMAP.md Phase 1 and PRIORITIES.md analysis, here are the priority features for completion:

### High Priority (P0) - Required for Phase 1 Completion
1. **Comprehensive Logging System** - Enable debugging and user support
2. **Error Handling & User Feedback** - Proper error dialogs and recovery
3. **Persistent Download Queue** - Queue survives app restart
4. **Full-Text Search** - Fast search across large libraries
5. **Download Profiles** - Quality presets (1080p, 720p, audio-only, etc.)

### Medium Priority (P1) - Essential for Beta
1. **Built-in Video Player** - Play videos without external player
2. **Watch History** - Track what's been watched
3. **Batch Operations** - Multi-select and bulk actions
4. **Subscription Import/Export** - OPML/JSON import from YouTube
5. **Scheduled Downloads** - Download at specific times

### Lower Priority (P2) - Nice to Have
1. **Smart Playlists** - Rule-based automatic playlists
2. **Download Scheduling** - Advanced scheduling with cron-like rules
3. **Statistics Dashboard** - Visual analytics of library
4. **Theme Customization** - Custom color schemes
5. **Keyboard Shortcuts** - Power user features

---

## 3. Feature Specifications

### 3.1 Comprehensive Logging System

**Title**: Structured Logging Infrastructure

**Description**: Replace Console.WriteLine with a proper structured logging framework (Serilog) to enable debugging, diagnostics, and support. All application events, errors, and performance metrics should be logged with appropriate levels and context.

**Architecture**:
- **Components**:
  - `LoggingService`: Centralized logging facade
  - Serilog sinks: File (rolling), Console (Debug mode)
  - `ILogger<T>` injection throughout application
  - Log enrichers: Timestamp, ThreadId, MachineName
  - Performance metrics logger

- **Data Flow**:
  ```
  Application Code
    → ILogger<T> (injected)
    → Serilog Pipeline
    → Enrichers (add context)
    → Sinks (File + Console)
    → Rolling log files (10MB max, 30 days retention)
  ```

**Database Schema**: N/A (file-based logging)

**Service Layer**:
```csharp
// Service interface
public interface ILoggingService
{
    void LogInformation(string message, params object[] args);
    void LogWarning(string message, params object[] args);
    void LogError(Exception ex, string message, params object[] args);
    void LogDebug(string message, params object[] args);
    void LogPerformance(string operation, TimeSpan duration);
}

// Implementation using Serilog
public class SerilogLoggingService : ILoggingService
{
    private readonly ILogger _logger;

    public SerilogLoggingService()
    {
        _logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .Enrich.WithThreadId()
            .Enrich.WithMachineName()
            .WriteTo.File(
                path: Path.Combine(GetLogPath(), "makeitoffline-.log"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10_485_760, // 10MB
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{ThreadId}] {Message:lj}{NewLine}{Exception}"
            )
            .WriteTo.Console()
            .CreateLogger();
    }

    // Implementation methods...
}
```

**UI Components**:
- Settings page: Log level selection (Debug, Info, Warning, Error)
- Help menu: "View Logs" button → opens log folder
- About dialog: Show current log file path

**Performance Targets**:
- Log write latency: <1ms (async writes)
- Log file rotation: Automatic at 10MB
- Disk space: Max 300MB (30 days × 10MB)
- Startup overhead: <50ms

**Dependencies**:
- None (can be implemented immediately)
- Serilog NuGet packages (Serilog, Serilog.Sinks.File, Serilog.Sinks.Console)

**Estimated Complexity**: Simple
- Implementation: 4 hours
- Integration: 4 hours
- Testing: 2 hours
- Total: 10 hours (~1-2 days)

**Testing Strategy**:
```csharp
[Fact]
public void LogInformation_ShouldWriteToFile()
{
    // Arrange
    var logPath = Path.GetTempPath();
    var service = new SerilogLoggingService(logPath);

    // Act
    service.LogInformation("Test message");

    // Assert
    var logFiles = Directory.GetFiles(logPath, "makeitoffline-*.log");
    Assert.NotEmpty(logFiles);
    var logContent = File.ReadAllText(logFiles[0]);
    Assert.Contains("Test message", logContent);
}

[Fact]
public void LogError_WithException_ShouldIncludeStackTrace()
{
    // Arrange & Act & Assert
}

[Fact]
public void LogPerformance_ShouldFormatDuration()
{
    // Arrange & Act & Assert
}
```

---

### 3.2 Error Handling & User Feedback System

**Title**: User-Facing Error Dialogs and Recovery

**Description**: Implement comprehensive error handling with user-friendly error dialogs, automatic recovery where possible, and detailed error reporting for support. Replace silent failures with actionable error messages.

**Architecture**:
- **Components**:
  - `ErrorHandlingService`: Global exception handler
  - `ErrorDialog` view: User-facing error UI
  - `ErrorReportGenerator`: Diagnostic information collector
  - `RecoveryService`: Automatic retry and recovery logic
  - Error categories: Network, File, Permission, Configuration, Unknown

- **Data Flow**:
  ```
  Exception Thrown
    → Try/Catch Block
    → ErrorHandlingService.Handle()
    → Categorize Error
    → Check Recovery Options
    → Show ErrorDialog (if user action needed)
    → Log Error Details
    → Optional: Generate Error Report
  ```

**Database Schema**:
```sql
CREATE TABLE ErrorLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp DATETIME NOT NULL,
    ErrorType TEXT NOT NULL,
    ErrorMessage TEXT NOT NULL,
    StackTrace TEXT,
    Context TEXT, -- JSON with operation context
    Resolved BOOLEAN DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_errorlog_timestamp ON ErrorLog(Timestamp);
CREATE INDEX idx_errorlog_resolved ON ErrorLog(Resolved);
```

**Service Layer**:
```csharp
public interface IErrorHandlingService
{
    Task<ErrorResolution> HandleErrorAsync(Exception ex, string context);
    Task<bool> TryRecoverAsync(Exception ex);
    ErrorReport GenerateErrorReport(Exception ex, string context);
    Task LogErrorAsync(Exception ex, string context);
}

public class ErrorResolution
{
    public bool Recovered { get; set; }
    public bool UserActionRequired { get; set; }
    public string UserMessage { get; set; }
    public List<ErrorAction> SuggestedActions { get; set; }
}

public class ErrorAction
{
    public string Label { get; set; } // e.g., "Retry", "Configure yt-dlp", "Report Bug"
    public Func<Task> Action { get; set; }
}

public class ErrorHandlingService : IErrorHandlingService
{
    private readonly ILoggingService _logger;
    private readonly IDialogService _dialogService;
    private readonly MakeItOfflineDbContext _dbContext;

    public async Task<ErrorResolution> HandleErrorAsync(Exception ex, string context)
    {
        // Log error
        await LogErrorAsync(ex, context);

        // Categorize error
        var category = CategorizeError(ex);

        // Try automatic recovery
        if (await TryRecoverAsync(ex))
        {
            return new ErrorResolution { Recovered = true };
        }

        // Create user-facing message
        var userMessage = CreateUserMessage(ex, category);
        var suggestedActions = GetSuggestedActions(ex, category);

        return new ErrorResolution
        {
            Recovered = false,
            UserActionRequired = true,
            UserMessage = userMessage,
            SuggestedActions = suggestedActions
        };
    }

    private ErrorCategory CategorizeError(Exception ex)
    {
        return ex switch
        {
            HttpRequestException => ErrorCategory.Network,
            UnauthorizedAccessException => ErrorCategory.Permission,
            FileNotFoundException => ErrorCategory.File,
            DirectoryNotFoundException => ErrorCategory.File,
            IOException => ErrorCategory.File,
            InvalidOperationException when ex.Message.Contains("yt-dlp") => ErrorCategory.Configuration,
            _ => ErrorCategory.Unknown
        };
    }

    // Additional methods...
}
```

**UI Components**:
```xml
<!-- ErrorDialog.axaml -->
<Window xmlns="https://github.com/avaloniaui"
        Title="Error Occurred"
        Width="600" Height="400"
        Classes="error-dialog">
    <DockPanel>
        <!-- Error Icon -->
        <StackPanel DockPanel.Dock="Top" Orientation="Horizontal" Margin="20">
            <PathIcon Data="{StaticResource ErrorIcon}" Foreground="Red" Width="48" Height="48"/>
            <TextBlock Text="{Binding ErrorTitle}" FontSize="20" FontWeight="Bold" VerticalAlignment="Center" Margin="15,0"/>
        </StackPanel>

        <!-- Error Message -->
        <TextBlock Text="{Binding ErrorMessage}"
                   TextWrapping="Wrap"
                   Margin="20"
                   DockPanel.Dock="Top"/>

        <!-- Suggested Actions -->
        <ItemsControl Items="{Binding SuggestedActions}" Margin="20" DockPanel.Dock="Top">
            <ItemsControl.ItemTemplate>
                <DataTemplate>
                    <Button Content="{Binding Label}"
                            Command="{Binding Action}"
                            Margin="0,5"/>
                </DataTemplate>
            </ItemsControl.ItemTemplate>
        </ItemsControl>

        <!-- Technical Details (Expandable) -->
        <Expander Header="Technical Details" Margin="20" DockPanel.Dock="Top">
            <TextBox Text="{Binding TechnicalDetails}"
                     IsReadOnly="True"
                     TextWrapping="Wrap"
                     FontFamily="Consolas"/>
        </Expander>

        <!-- Buttons -->
        <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Margin="20">
            <Button Content="Copy Error Report" Command="{Binding CopyErrorCommand}"/>
            <Button Content="Close" Command="{Binding CloseCommand}" Margin="10,0,0,0"/>
        </StackPanel>
    </DockPanel>
</Window>
```

**Performance Targets**:
- Error handling overhead: <10ms
- Dialog show time: <100ms
- Error report generation: <500ms

**Dependencies**:
- Logging System (3.1) - for error logging

**Estimated Complexity**: Medium
- Implementation: 8 hours
- UI design: 4 hours
- Integration: 6 hours
- Testing: 4 hours
- Total: 22 hours (~3 days)

**Testing Strategy**:
```csharp
[Fact]
public async Task HandleErrorAsync_NetworkError_ShouldSuggestRetry()
{
    // Arrange
    var service = CreateErrorHandlingService();
    var ex = new HttpRequestException("Connection timeout");

    // Act
    var resolution = await service.HandleErrorAsync(ex, "Downloading video");

    // Assert
    Assert.False(resolution.Recovered);
    Assert.True(resolution.UserActionRequired);
    Assert.Contains("network", resolution.UserMessage, StringComparison.OrdinalIgnoreCase);
    Assert.Contains(resolution.SuggestedActions, a => a.Label == "Retry");
}

[Fact]
public async Task TryRecoverAsync_FileNotFound_ShouldReturnFalse()
{
    // Test automatic recovery attempts
}

[Fact]
public void CategorizeError_HttpRequestException_ShouldReturnNetwork()
{
    // Test error categorization
}
```

---

### 3.3 Persistent Download Queue

**Title**: Queue State Persistence Across Restarts

**Description**: Ensure the download queue survives application restarts. Save queue state to database, restore on startup, and allow users to resume interrupted downloads.

**Architecture**:
- **Components**:
  - `DownloadQueuePersistence`: Save/restore queue state
  - Enhanced `DownloadService`: Queue management with persistence
  - `QueueRestoration` service: Restore queue on startup
  - Queue state: Items, order, status, progress

- **Data Flow**:
  ```
  Add to Queue → Save to DB (immediate)
  Download Progress → Update DB (every 5s)
  App Shutdown → Save current state
  App Startup → Restore queue → Resume downloads
  ```

**Database Schema**:
```sql
-- Add new table for queue persistence
CREATE TABLE DownloadQueue (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    VideoId INTEGER NOT NULL,
    Position INTEGER NOT NULL,
    Status TEXT NOT NULL, -- Queued, Downloading, Paused, Complete, Failed
    Progress REAL DEFAULT 0, -- 0-100
    Priority INTEGER DEFAULT 0,
    AddedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    StartedAt DATETIME,
    CompletedAt DATETIME,
    ErrorMessage TEXT,
    RetryCount INTEGER DEFAULT 0,
    FOREIGN KEY (VideoId) REFERENCES Videos(Id) ON DELETE CASCADE
);

CREATE INDEX idx_downloadqueue_position ON DownloadQueue(Position);
CREATE INDEX idx_downloadqueue_status ON DownloadQueue(Status);
CREATE INDEX idx_downloadqueue_priority ON DownloadQueue(Priority DESC, Position ASC);

-- Add to Video table
ALTER TABLE Videos ADD COLUMN QueuePosition INTEGER;
```

**Service Layer**:
```csharp
public interface IDownloadQueueService
{
    Task<DownloadQueueItem> AddToQueueAsync(string url, DownloadOptions options);
    Task RemoveFromQueueAsync(int queueItemId);
    Task<IEnumerable<DownloadQueueItem>> GetQueueAsync();
    Task ReorderQueueAsync(int queueItemId, int newPosition);
    Task PauseAsync(int queueItemId);
    Task ResumeAsync(int queueItemId);
    Task PauseAllAsync();
    Task ResumeAllAsync();
    Task ClearCompletedAsync();
    Task RestoreQueueAsync(); // Called on startup
}

public class DownloadQueueService : IDownloadQueueService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly IDownloadService _downloadService;
    private readonly ILoggingService _logger;

    public async Task<DownloadQueueItem> AddToQueueAsync(string url, DownloadOptions options)
    {
        // Create video entity if doesn't exist
        var video = await _dbContext.Videos.FirstOrDefaultAsync(v => v.Url == url);
        if (video == null)
        {
            video = new Video
            {
                Url = url,
                Title = "Fetching...",
                Status = DownloadStatus.Queued,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.Videos.Add(video);
            await _dbContext.SaveChangesAsync();
        }

        // Get next position in queue
        var maxPosition = await _dbContext.DownloadQueue
            .MaxAsync(q => (int?)q.Position) ?? 0;

        // Create queue item
        var queueItem = new DownloadQueueItem
        {
            VideoId = video.Id,
            Position = maxPosition + 1,
            Status = "Queued",
            Priority = options.Priority,
            AddedAt = DateTime.UtcNow
        };

        _dbContext.DownloadQueue.Add(queueItem);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Added video {Url} to download queue at position {Position}", url, queueItem.Position);

        // Trigger download processing
        await ProcessQueueAsync();

        return queueItem;
    }

    public async Task RestoreQueueAsync()
    {
        _logger.LogInformation("Restoring download queue from database");

        // Get all incomplete queue items
        var incompleteItems = await _dbContext.DownloadQueue
            .Where(q => q.Status == "Queued" || q.Status == "Downloading" || q.Status == "Paused")
            .OrderBy(q => q.Priority)
            .ThenBy(q => q.Position)
            .Include(q => q.Video)
            .ToListAsync();

        _logger.LogInformation("Found {Count} incomplete downloads to restore", incompleteItems.Count);

        // Reset "Downloading" items back to "Queued" (in case app crashed during download)
        foreach (var item in incompleteItems.Where(i => i.Status == "Downloading"))
        {
            item.Status = "Queued";
            _logger.LogInformation("Reset video {Title} from Downloading to Queued", item.Video.Title);
        }

        await _dbContext.SaveChangesAsync();

        // Resume downloads (respecting pause state)
        foreach (var item in incompleteItems.Where(i => i.Status == "Queued"))
        {
            await ResumeAsync(item.Id);
        }
    }

    private async Task ProcessQueueAsync()
    {
        // Get next queued item
        var nextItem = await _dbContext.DownloadQueue
            .Where(q => q.Status == "Queued")
            .OrderBy(q => q.Priority)
            .ThenBy(q => q.Position)
            .Include(q => q.Video)
            .FirstOrDefaultAsync();

        if (nextItem != null)
        {
            await StartDownloadAsync(nextItem);
        }
    }

    // Additional methods...
}
```

**UI Components**:
- Main window: Queue panel showing all items
- Context menu: Pause, Resume, Remove, Move Up/Down
- Status bar: Queue progress (3/10 complete, 2 downloading)
- Settings: Auto-start queue on startup (default: true)

**Performance Targets**:
- Queue save latency: <5ms per item
- Queue restore time: <500ms for 1000 items
- UI update frequency: Every 1 second

**Dependencies**:
- Logging System (3.1) - for queue operations logging

**Estimated Complexity**: Medium
- Implementation: 12 hours
- Database changes: 2 hours
- UI integration: 6 hours
- Testing: 4 hours
- Total: 24 hours (~3 days)

**Testing Strategy**:
```csharp
[Fact]
public async Task AddToQueueAsync_ShouldPersistToDatabase()
{
    // Arrange
    var service = CreateDownloadQueueService();
    var url = "https://www.youtube.com/watch?v=test";

    // Act
    var queueItem = await service.AddToQueueAsync(url, new DownloadOptions());

    // Assert
    var dbItem = await _dbContext.DownloadQueue.FindAsync(queueItem.Id);
    Assert.NotNull(dbItem);
    Assert.Equal(url, dbItem.Video.Url);
}

[Fact]
public async Task RestoreQueueAsync_ShouldResumeIncompleteDownloads()
{
    // Arrange: Create incomplete queue items in DB
    // Act: Call RestoreQueueAsync
    // Assert: Verify items were resumed
}

[Fact]
public async Task ReorderQueueAsync_ShouldUpdatePositions()
{
    // Test queue reordering
}
```

---

### 3.4 Full-Text Search with SQLite FTS5

**Title**: Fast Full-Text Search for Large Libraries

**Description**: Implement SQLite FTS5 (Full-Text Search) for blazing-fast search across all video metadata fields. Support complex queries, search highlighting, and search-as-you-type with <100ms response time.

**Architecture**:
- **Components**:
  - `SearchService`: High-level search API
  - `VideoSearchIndex`: FTS5 virtual table for videos
  - `SearchQueryParser`: Convert user input to FTS5 query
  - `SearchResultHighlighter`: Highlight matching terms
  - Search history tracker

- **Data Flow**:
  ```
  User Types Query
    → Debounce (300ms)
    → SearchService.SearchAsync()
    → Parse Query (with operators: AND, OR, NOT, "exact phrase")
    → FTS5 Virtual Table Query
    → Rank Results (BM25 algorithm)
    → Highlight Matches
    → Return Top 100 Results
  ```

**Database Schema**:
```sql
-- Create FTS5 virtual table for video search
CREATE VIRTUAL TABLE VideoSearchIndex USING fts5(
    title,
    description,
    uploader,
    channel_name,
    tags,
    content='Videos',
    content_rowid='Id'
);

-- Triggers to keep FTS index in sync with Videos table
CREATE TRIGGER video_search_insert AFTER INSERT ON Videos BEGIN
    INSERT INTO VideoSearchIndex(rowid, title, description, uploader, channel_name, tags)
    SELECT
        new.Id,
        new.Title,
        new.Description,
        new.Uploader,
        (SELECT Name FROM Channels WHERE Id = new.ChannelId),
        (SELECT GROUP_CONCAT(Name, ' ') FROM Tags JOIN VideoTag ON Tags.Id = VideoTag.TagId WHERE VideoTag.VideoId = new.Id)
    ;
END;

CREATE TRIGGER video_search_update AFTER UPDATE ON Videos BEGIN
    DELETE FROM VideoSearchIndex WHERE rowid = old.Id;
    INSERT INTO VideoSearchIndex(rowid, title, description, uploader, channel_name, tags)
    SELECT
        new.Id,
        new.Title,
        new.Description,
        new.Uploader,
        (SELECT Name FROM Channels WHERE Id = new.ChannelId),
        (SELECT GROUP_CONCAT(Name, ' ') FROM Tags JOIN VideoTag ON Tags.Id = VideoTag.TagId WHERE VideoTag.VideoId = new.Id)
    ;
END;

CREATE TRIGGER video_search_delete AFTER DELETE ON Videos BEGIN
    DELETE FROM VideoSearchIndex WHERE rowid = old.Id;
END;

-- Table for saved searches
CREATE TABLE SavedSearches (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Query TEXT NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    LastUsed DATETIME DEFAULT CURRENT_TIMESTAMP,
    UseCount INTEGER DEFAULT 0
);

-- Table for search history
CREATE TABLE SearchHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Query TEXT NOT NULL,
    ResultCount INTEGER,
    SearchedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_searchhistory_query ON SearchHistory(Query);
CREATE INDEX idx_searchhistory_searchedat ON SearchHistory(SearchedAt DESC);
```

**Service Layer**:
```csharp
public interface ISearchService
{
    Task<SearchResult> SearchAsync(string query, SearchOptions options = null);
    Task<IEnumerable<string>> GetSearchSuggestionsAsync(string partialQuery);
    Task<SavedSearch> SaveSearchAsync(string name, string query);
    Task<IEnumerable<SavedSearch>> GetSavedSearchesAsync();
    Task<IEnumerable<string>> GetSearchHistoryAsync(int limit = 10);
    Task ClearSearchHistoryAsync();
}

public class SearchOptions
{
    public int Skip { get; set; } = 0;
    public int Take { get; set; } = 100;
    public VideoSortBy SortBy { get; set; } = VideoSortBy.Relevance;
    public bool Descending { get; set; } = true;
    public DownloadStatus? StatusFilter { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public long? MinFileSize { get; set; }
    public long? MaxFileSize { get; set; }
    public TimeSpan? MinDuration { get; set; }
    public TimeSpan? MaxDuration { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class SearchResult
{
    public List<VideoSearchMatch> Videos { get; set; }
    public int TotalCount { get; set; }
    public TimeSpan SearchTime { get; set; }
    public string Query { get; set; }
}

public class VideoSearchMatch
{
    public Video Video { get; set; }
    public double RelevanceScore { get; set; }
    public Dictionary<string, string> Highlights { get; set; } // Field → Highlighted snippet
}

public class SearchService : ISearchService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly ILoggingService _logger;

    public async Task<SearchResult> SearchAsync(string query, SearchOptions options = null)
    {
        var stopwatch = Stopwatch.StartNew();
        options ??= new SearchOptions();

        _logger.LogDebug("Searching for: {Query} with options {@Options}", query, options);

        // Parse and sanitize query for FTS5
        var ftsQuery = ParseQueryForFts5(query);

        // Build SQL query with FTS5
        var sql = @"
            SELECT v.*,
                   bm25(vsi.rowid) as relevance,
                   snippet(VideoSearchIndex, 0, '<mark>', '</mark>', '...', 32) as title_snippet,
                   snippet(VideoSearchIndex, 1, '<mark>', '</mark>', '...', 64) as description_snippet
            FROM Videos v
            INNER JOIN VideoSearchIndex vsi ON v.Id = vsi.rowid
            WHERE VideoSearchIndex MATCH @query
        ";

        // Add additional filters
        if (options.StatusFilter.HasValue)
            sql += " AND v.Status = @status";
        if (options.FromDate.HasValue)
            sql += " AND v.DownloadedAt >= @fromDate";
        if (options.ToDate.HasValue)
            sql += " AND v.DownloadedAt <= @toDate";
        if (options.MinFileSize.HasValue)
            sql += " AND v.FileSizeBytes >= @minSize";
        if (options.MaxFileSize.HasValue)
            sql += " AND v.FileSizeBytes <= @maxSize";
        if (options.MinDuration.HasValue)
            sql += " AND v.Duration >= @minDuration";
        if (options.MaxDuration.HasValue)
            sql += " AND v.Duration <= @maxDuration";

        // Add sorting
        sql += options.SortBy switch
        {
            VideoSortBy.Relevance => " ORDER BY relevance DESC",
            VideoSortBy.DateDownloaded => " ORDER BY v.DownloadedAt " + (options.Descending ? "DESC" : "ASC"),
            VideoSortBy.Title => " ORDER BY v.Title " + (options.Descending ? "DESC" : "ASC"),
            _ => " ORDER BY relevance DESC"
        };

        // Add pagination
        sql += " LIMIT @take OFFSET @skip";

        // Execute query
        var results = await _dbContext.Database
            .SqlQueryRaw<VideoSearchRaw>(sql,
                new SqliteParameter("@query", ftsQuery),
                new SqliteParameter("@skip", options.Skip),
                new SqliteParameter("@take", options.Take),
                // ... other parameters
            )
            .ToListAsync();

        // Convert to search matches with highlights
        var matches = results.Select(r => new VideoSearchMatch
        {
            Video = r.Video,
            RelevanceScore = r.Relevance,
            Highlights = new Dictionary<string, string>
            {
                ["title"] = r.TitleSnippet,
                ["description"] = r.DescriptionSnippet
            }
        }).ToList();

        // Get total count (without pagination)
        var totalCount = await _dbContext.Database
            .SqlQueryRaw<int>($"SELECT COUNT(*) FROM ({sql.Replace("LIMIT @take OFFSET @skip", "")})")
            .FirstAsync();

        stopwatch.Stop();

        // Save to search history
        await SaveSearchHistoryAsync(query, totalCount);

        _logger.LogInformation("Search completed in {Time}ms, found {Count} results", stopwatch.ElapsedMilliseconds, totalCount);

        return new SearchResult
        {
            Videos = matches,
            TotalCount = totalCount,
            SearchTime = stopwatch.Elapsed,
            Query = query
        };
    }

    private string ParseQueryForFts5(string query)
    {
        // Convert user-friendly query to FTS5 syntax
        // Examples:
        //   "gaming tutorial" → "gaming tutorial"
        //   gaming AND tutorial → gaming AND tutorial
        //   "exact phrase" music → "exact phrase" music
        //   NOT ads → NOT ads

        // Escape special characters
        query = query.Replace("\"", "\"\"");

        // If no operators, treat as phrase
        if (!query.Contains(" AND ", StringComparison.OrdinalIgnoreCase) &&
            !query.Contains(" OR ", StringComparison.OrdinalIgnoreCase) &&
            !query.Contains(" NOT ", StringComparison.OrdinalIgnoreCase))
        {
            // Split into words and use NEAR operator for proximity search
            var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 1)
            {
                return string.Join(" ", words.Select(w => $"\"{w}\""));
            }
        }

        return query;
    }

    // Additional methods...
}
```

**UI Components**:
```xml
<!-- SearchBar with suggestions -->
<AutoCompleteBox x:Name="SearchBox"
                 ItemsSource="{Binding SearchSuggestions}"
                 Text="{Binding SearchQuery}"
                 Watermark="Search videos, channels, descriptions..."
                 MinimumPrefixLength="2"
                 AsyncPopulator="{Binding LoadSuggestionsAsync}">
    <AutoCompleteBox.ItemTemplate>
        <DataTemplate>
            <StackPanel Orientation="Horizontal">
                <PathIcon Data="{StaticResource SearchIcon}" Width="16" Height="16" Margin="0,0,8,0"/>
                <TextBlock Text="{Binding}"/>
            </StackPanel>
        </DataTemplate>
    </AutoCompleteBox.ItemTemplate>
</AutoCompleteBox>

<!-- Advanced search filters (collapsible) -->
<Expander Header="Advanced Filters" Margin="0,10">
    <StackPanel Spacing="10">
        <StackPanel Orientation="Horizontal">
            <TextBlock Text="Date Range:" Width="100"/>
            <DatePicker SelectedDate="{Binding FromDate}"/>
            <TextBlock Text="to" Margin="10,0"/>
            <DatePicker SelectedDate="{Binding ToDate}"/>
        </StackPanel>

        <StackPanel Orientation="Horizontal">
            <TextBlock Text="Duration:" Width="100"/>
            <NumericUpDown Value="{Binding MinDuration}" Minimum="0" FormatString="00:00:00"/>
            <TextBlock Text="to" Margin="10,0"/>
            <NumericUpDown Value="{Binding MaxDuration}" Minimum="0" FormatString="00:00:00"/>
        </StackPanel>

        <StackPanel Orientation="Horizontal">
            <TextBlock Text="File Size:" Width="100"/>
            <NumericUpDown Value="{Binding MinFileSize}" Minimum="0" FormatString="0 MB"/>
            <TextBlock Text="to" Margin="10,0"/>
            <NumericUpDown Value="{Binding MaxFileSize}" Minimum="0" FormatString="0 MB"/>
        </StackPanel>

        <StackPanel Orientation="Horizontal">
            <TextBlock Text="Tags:" Width="100"/>
            <ListBox Items="{Binding AvailableTags}"
                     SelectedItems="{Binding SelectedTags}"
                     SelectionMode="Multiple"/>
        </StackPanel>
    </StackPanel>
</Expander>

<!-- Search results with highlights -->
<ItemsControl Items="{Binding SearchResults}">
    <ItemsControl.ItemTemplate>
        <DataTemplate>
            <Border BorderBrush="#333" BorderThickness="1" Margin="0,5" Padding="10">
                <StackPanel>
                    <TextBlock>
                        <Run Text="{Binding Video.Title}"/>
                        <Run Text=" • " Foreground="Gray"/>
                        <Run Text="{Binding RelevanceScore, StringFormat='{}{0:P0} match'}" Foreground="Gray"/>
                    </TextBlock>

                    <!-- Highlighted snippet -->
                    <TextBlock Text="{Binding Highlights[description]}"
                               TextWrapping="Wrap"
                               Foreground="Gray"
                               Margin="0,5,0,0">
                        <!-- Note: Need HTML to TextBlock converter for <mark> tags -->
                    </TextBlock>
                </StackPanel>
            </Border>
        </DataTemplate>
    </ItemsControl.ItemTemplate>
</ItemsControl>

<!-- Saved searches sidebar -->
<ListBox Items="{Binding SavedSearches}" Header="Saved Searches">
    <ListBox.ItemTemplate>
        <DataTemplate>
            <StackPanel Orientation="Horizontal">
                <PathIcon Data="{StaticResource BookmarkIcon}" Width="16" Height="16"/>
                <TextBlock Text="{Binding Name}" Margin="8,0"/>
                <TextBlock Text="{Binding UseCount, StringFormat='({0})'}"
                           Foreground="Gray"
                           Margin="5,0"/>
            </StackPanel>
        </DataTemplate>
    </ListBox.ItemTemplate>
</ListBox>
```

**Performance Targets**:
- Search latency: <100ms for 100,000 videos
- Index build time: <5 seconds for 100,000 videos
- Suggestion latency: <50ms
- Memory overhead: <50MB for FTS5 index

**Dependencies**:
- None (SQLite FTS5 is built-in)

**Estimated Complexity**: Complex
- Implementation: 16 hours
- Database schema: 4 hours
- UI components: 8 hours
- Testing: 6 hours
- Performance tuning: 4 hours
- Total: 38 hours (~5 days)

**Testing Strategy**:
```csharp
[Fact]
public async Task SearchAsync_SimpleQuery_ShouldReturnRelevantResults()
{
    // Arrange: Seed database with test videos
    var service = CreateSearchService();
    await SeedTestVideos();

    // Act
    var result = await service.SearchAsync("gaming tutorial");

    // Assert
    Assert.NotEmpty(result.Videos);
    Assert.All(result.Videos, v =>
        Assert.True(
            v.Video.Title.Contains("gaming", StringComparison.OrdinalIgnoreCase) ||
            v.Video.Title.Contains("tutorial", StringComparison.OrdinalIgnoreCase) ||
            v.Video.Description.Contains("gaming", StringComparison.OrdinalIgnoreCase) ||
            v.Video.Description.Contains("tutorial", StringComparison.OrdinalIgnoreCase)
        )
    );
}

[Fact]
public async Task SearchAsync_WithFilters_ShouldApplyAllFilters()
{
    // Test date range, file size, duration filters
}

[Fact]
public async Task SearchAsync_Performance_ShouldCompleteUnder100ms()
{
    // Arrange: Seed 100,000 videos
    var service = CreateSearchService();
    await Seed100KVideos();

    // Act
    var stopwatch = Stopwatch.StartNew();
    var result = await service.SearchAsync("test");
    stopwatch.Stop();

    // Assert
    Assert.True(stopwatch.ElapsedMilliseconds < 100,
        $"Search took {stopwatch.ElapsedMilliseconds}ms, expected <100ms");
}

[Fact]
public async Task FtsIndexTriggers_OnVideoInsert_ShouldUpdateIndex()
{
    // Test that FTS5 index stays in sync
}
```

---

### 3.5 Download Profiles System

**Title**: Quality Presets and Download Profiles

**Description**: Allow users to create and manage download profiles (quality presets) for common scenarios: "1080p Best", "720p Mobile", "Audio Only", "4K Archive", etc. Profiles define format, quality, codec, and post-processing options.

**Architecture**:
- **Components**:
  - `DownloadProfileService`: Manage profiles
  - `DownloadProfile` entity: Profile definition
  - Profile presets: Built-in profiles for common scenarios
  - Profile selector UI: Choose profile before download
  - Per-subscription profiles: Different profiles for different channels

- **Data Flow**:
  ```
  User Adds Download
    → Select Profile (or use default)
    → Profile → yt-dlp Options
    → Download with Options
    → Post-process (if profile specifies)
  ```

**Database Schema**:
```sql
CREATE TABLE DownloadProfiles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE,
    Description TEXT,
    IsBuiltIn BOOLEAN DEFAULT 0,
    IsDefault BOOLEAN DEFAULT 0,

    -- Video options
    VideoFormat TEXT, -- e.g., "bestvideo", "mp4", "webm"
    VideoQuality TEXT, -- e.g., "1080", "720", "best"
    VideoCodec TEXT, -- e.g., "h264", "vp9", "av1"

    -- Audio options
    AudioFormat TEXT, -- e.g., "bestaudio", "m4a", "mp3"
    AudioQuality TEXT, -- e.g., "192", "320", "best"
    AudioCodec TEXT, -- e.g., "aac", "opus", "mp3"

    -- Combined options
    Format TEXT, -- yt-dlp format string (overrides individual options)

    -- Post-processing
    ConvertToFormat TEXT, -- e.g., "mp4", "mkv", "mp3"
    EmbedThumbnail BOOLEAN DEFAULT 0,
    EmbedSubtitles BOOLEAN DEFAULT 0,
    EmbedMetadata BOOLEAN DEFAULT 1,
    ExtractAudio BOOLEAN DEFAULT 0,

    -- File options
    FileNameTemplate TEXT, -- e.g., "%(title)s-%(id)s.%(ext)s"
    OutputDirectory TEXT, -- Relative to main download folder

    -- Subtitle options
    DownloadSubtitles BOOLEAN DEFAULT 0,
    SubtitleLanguages TEXT, -- Comma-separated: "en,es,fr"
    AutoGeneratedSubtitles BOOLEAN DEFAULT 0,

    -- Advanced options
    CustomOptions TEXT, -- JSON: Additional yt-dlp options

    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- Built-in profiles (inserted on first run)
INSERT INTO DownloadProfiles (Name, Description, IsBuiltIn, IsDefault, Format, ConvertToFormat) VALUES
('1080p Best', '1080p video with best audio', 1, 1, 'bestvideo[height<=1080]+bestaudio/best[height<=1080]', 'mp4'),
('720p Mobile', '720p video optimized for mobile', 1, 0, 'bestvideo[height<=720]+bestaudio/best[height<=720]', 'mp4'),
('Audio Only', 'Extract audio only (MP3)', 1, 0, 'bestaudio', 'mp3'),
('4K Archive', '4K video with best audio', 1, 0, 'bestvideo[height<=2160]+bestaudio/best[height<=2160]', 'mkv'),
('Best Available', 'Best quality available', 1, 0, 'best', NULL);

-- Link profiles to channels/playlists
CREATE TABLE ChannelProfiles (
    ChannelId INTEGER NOT NULL,
    ProfileId INTEGER NOT NULL,
    PRIMARY KEY (ChannelId, ProfileId),
    FOREIGN KEY (ChannelId) REFERENCES Channels(Id) ON DELETE CASCADE,
    FOREIGN KEY (ProfileId) REFERENCES DownloadProfiles(Id) ON DELETE CASCADE
);

CREATE TABLE PlaylistProfiles (
    PlaylistId INTEGER NOT NULL,
    ProfileId INTEGER NOT NULL,
    PRIMARY KEY (PlaylistId, ProfileId),
    FOREIGN KEY (PlaylistId) REFERENCES Playlists(Id) ON DELETE CASCADE,
    FOREIGN KEY (ProfileId) REFERENCES DownloadProfiles(Id) ON DELETE CASCADE
);

-- Track which profile was used for each video
ALTER TABLE Videos ADD COLUMN ProfileId INTEGER REFERENCES DownloadProfiles(Id);
```

**Service Layer**:
```csharp
public interface IDownloadProfileService
{
    Task<IEnumerable<DownloadProfile>> GetAllProfilesAsync();
    Task<DownloadProfile> GetDefaultProfileAsync();
    Task<DownloadProfile> GetProfileByIdAsync(int id);
    Task<DownloadProfile> CreateProfileAsync(DownloadProfile profile);
    Task<DownloadProfile> UpdateProfileAsync(DownloadProfile profile);
    Task DeleteProfileAsync(int id);
    Task SetDefaultProfileAsync(int id);
    OptionSet ConvertToYtDlpOptions(DownloadProfile profile);
    Task SeedBuiltInProfilesAsync();
}

public class DownloadProfile
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public bool IsBuiltIn { get; set; }
    public bool IsDefault { get; set; }

    // Video
    public string? VideoFormat { get; set; }
    public string? VideoQuality { get; set; }
    public string? VideoCodec { get; set; }

    // Audio
    public string? AudioFormat { get; set; }
    public string? AudioQuality { get; set; }
    public string? AudioCodec { get; set; }

    // Combined
    public string? Format { get; set; } // Overrides individual options

    // Post-processing
    public string? ConvertToFormat { get; set; }
    public bool EmbedThumbnail { get; set; }
    public bool EmbedSubtitles { get; set; }
    public bool EmbedMetadata { get; set; } = true;
    public bool ExtractAudio { get; set; }

    // File options
    public string? FileNameTemplate { get; set; }
    public string? OutputDirectory { get; set; }

    // Subtitles
    public bool DownloadSubtitles { get; set; }
    public string? SubtitleLanguages { get; set; }
    public bool AutoGeneratedSubtitles { get; set; }

    // Advanced
    public string? CustomOptions { get; set; } // JSON

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class DownloadProfileService : IDownloadProfileService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly ILoggingService _logger;

    public OptionSet ConvertToYtDlpOptions(DownloadProfile profile)
    {
        var options = new OptionSet();

        // Format (most important option)
        if (!string.IsNullOrEmpty(profile.Format))
        {
            options.Format = profile.Format;
        }
        else
        {
            // Build format string from individual options
            var formatParts = new List<string>();

            if (!string.IsNullOrEmpty(profile.VideoFormat))
            {
                var videoFilter = profile.VideoFormat;
                if (!string.IsNullOrEmpty(profile.VideoQuality))
                    videoFilter += $"[height<={profile.VideoQuality}]";
                if (!string.IsNullOrEmpty(profile.VideoCodec))
                    videoFilter += $"[vcodec={profile.VideoCodec}]";
                formatParts.Add(videoFilter);
            }

            if (!string.IsNullOrEmpty(profile.AudioFormat))
            {
                var audioFilter = profile.AudioFormat;
                if (!string.IsNullOrEmpty(profile.AudioQuality))
                    audioFilter += $"[abr<={profile.AudioQuality}]";
                if (!string.IsNullOrEmpty(profile.AudioCodec))
                    audioFilter += $"[acodec={profile.AudioCodec}]";
                formatParts.Add(audioFilter);
            }

            if (formatParts.Any())
                options.Format = string.Join("+", formatParts);
        }

        // Output template
        if (!string.IsNullOrEmpty(profile.FileNameTemplate))
        {
            var outputDir = profile.OutputDirectory ?? "";
            options.Output = Path.Combine(outputDir, profile.FileNameTemplate);
        }

        // Subtitles
        if (profile.DownloadSubtitles)
        {
            options.WriteSubtitles = true;
            if (!string.IsNullOrEmpty(profile.SubtitleLanguages))
                options.SubLangs = profile.SubtitleLanguages;
            if (profile.AutoGeneratedSubtitles)
                options.WriteAutoSubs = true;
        }

        // Post-processing
        if (!string.IsNullOrEmpty(profile.ConvertToFormat))
        {
            options.RecodeVideo = profile.ConvertToFormat;
        }

        if (profile.ExtractAudio)
        {
            options.ExtractAudio = true;
            if (!string.IsNullOrEmpty(profile.AudioFormat))
                options.AudioFormat = profile.AudioFormat;
        }

        if (profile.EmbedThumbnail)
            options.EmbedThumbnail = true;

        if (profile.EmbedSubtitles)
            options.EmbedSubs = true;

        if (profile.EmbedMetadata)
            options.AddMetadata = true;

        // Custom options (advanced users)
        if (!string.IsNullOrEmpty(profile.CustomOptions))
        {
            var customOpts = JsonSerializer.Deserialize<Dictionary<string, object>>(profile.CustomOptions);
            // Apply custom options to OptionSet
            // (requires reflection or custom parsing)
        }

        return options;
    }

    public async Task SeedBuiltInProfilesAsync()
    {
        // Check if built-in profiles already exist
        var existingBuiltIns = await _dbContext.DownloadProfiles
            .Where(p => p.IsBuiltIn)
            .CountAsync();

        if (existingBuiltIns > 0)
        {
            _logger.LogDebug("Built-in profiles already exist, skipping seed");
            return;
        }

        _logger.LogInformation("Seeding built-in download profiles");

        var builtInProfiles = new[]
        {
            new DownloadProfile
            {
                Name = "1080p Best",
                Description = "1080p video with best audio quality",
                IsBuiltIn = true,
                IsDefault = true,
                Format = "bestvideo[height<=1080]+bestaudio/best[height<=1080]",
                ConvertToFormat = "mp4",
                EmbedMetadata = true,
                EmbedThumbnail = true
            },
            new DownloadProfile
            {
                Name = "720p Mobile",
                Description = "720p video optimized for mobile devices",
                IsBuiltIn = true,
                Format = "bestvideo[height<=720]+bestaudio/best[height<=720]",
                ConvertToFormat = "mp4",
                EmbedMetadata = true
            },
            new DownloadProfile
            {
                Name = "Audio Only",
                Description = "Extract audio only (best quality MP3)",
                IsBuiltIn = true,
                Format = "bestaudio",
                ExtractAudio = true,
                AudioFormat = "mp3",
                AudioQuality = "320",
                EmbedMetadata = true,
                EmbedThumbnail = true
            },
            new DownloadProfile
            {
                Name = "4K Archive",
                Description = "4K video with best audio (MKV container)",
                IsBuiltIn = true,
                Format = "bestvideo[height<=2160]+bestaudio/best[height<=2160]",
                ConvertToFormat = "mkv",
                EmbedMetadata = true,
                EmbedThumbnail = true,
                EmbedSubtitles = true,
                DownloadSubtitles = true,
                SubtitleLanguages = "en"
            },
            new DownloadProfile
            {
                Name = "Best Available",
                Description = "Highest quality available",
                IsBuiltIn = true,
                Format = "best",
                EmbedMetadata = true
            }
        };

        foreach (var profile in builtInProfiles)
        {
            _dbContext.DownloadProfiles.Add(profile);
        }

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Seeded {Count} built-in profiles", builtInProfiles.Length);
    }

    // Additional methods...
}
```

**UI Components**:
```xml
<!-- Profile selector in Add Download dialog -->
<ComboBox Items="{Binding AvailableProfiles}"
          SelectedItem="{Binding SelectedProfile}"
          HorizontalAlignment="Stretch"
          Margin="0,10">
    <ComboBox.ItemTemplate>
        <DataTemplate>
            <StackPanel>
                <TextBlock Text="{Binding Name}" FontWeight="Bold"/>
                <TextBlock Text="{Binding Description}"
                           FontSize="11"
                           Foreground="Gray"
                           TextWrapping="Wrap"/>
            </StackPanel>
        </DataTemplate>
    </ComboBox.ItemTemplate>
</ComboBox>

<!-- Profile management window -->
<Window Title="Download Profiles" Width="800" Height="600">
    <Grid ColumnDefinitions="200,*">
        <!-- Profile list -->
        <ListBox Grid.Column="0" Items="{Binding Profiles}" SelectedItem="{Binding SelectedProfile}">
            <ListBox.ItemTemplate>
                <DataTemplate>
                    <StackPanel>
                        <TextBlock Text="{Binding Name}"/>
                        <TextBlock Text="(Built-in)"
                                   FontSize="10"
                                   Foreground="Gray"
                                   IsVisible="{Binding IsBuiltIn}"/>
                    </StackPanel>
                </DataTemplate>
            </ListBox.ItemTemplate>
        </ListBox>

        <!-- Profile editor -->
        <ScrollViewer Grid.Column="1" Padding="20">
            <StackPanel Spacing="15" IsEnabled="{Binding !SelectedProfile.IsBuiltIn}">
                <TextBox Text="{Binding SelectedProfile.Name}" Watermark="Profile Name"/>
                <TextBox Text="{Binding SelectedProfile.Description}"
                         Watermark="Description"
                         TextWrapping="Wrap"/>

                <Separator/>

                <TextBlock Text="Video Quality" FontWeight="Bold"/>
                <ComboBox SelectedItem="{Binding SelectedProfile.VideoQuality}">
                    <ComboBoxItem Content="Best Available"/>
                    <ComboBoxItem Content="2160p (4K)"/>
                    <ComboBoxItem Content="1440p (2K)"/>
                    <ComboBoxItem Content="1080p (Full HD)"/>
                    <ComboBoxItem Content="720p (HD)"/>
                    <ComboBoxItem Content="480p (SD)"/>
                </ComboBox>

                <TextBlock Text="Audio Quality" FontWeight="Bold"/>
                <ComboBox SelectedItem="{Binding SelectedProfile.AudioQuality}">
                    <ComboBoxItem Content="Best Available"/>
                    <ComboBoxItem Content="320 kbps"/>
                    <ComboBoxItem Content="256 kbps"/>
                    <ComboBoxItem Content="192 kbps"/>
                    <ComboBoxItem Content="128 kbps"/>
                </ComboBox>

                <Separator/>

                <CheckBox IsChecked="{Binding SelectedProfile.ExtractAudio}">
                    Extract audio only
                </CheckBox>

                <CheckBox IsChecked="{Binding SelectedProfile.EmbedThumbnail}">
                    Embed thumbnail in file
                </CheckBox>

                <CheckBox IsChecked="{Binding SelectedProfile.EmbedMetadata}">
                    Embed metadata
                </CheckBox>

                <CheckBox IsChecked="{Binding SelectedProfile.DownloadSubtitles}">
                    Download subtitles
                </CheckBox>

                <TextBox Text="{Binding SelectedProfile.SubtitleLanguages}"
                         Watermark="Subtitle languages (e.g., en,es,fr)"
                         IsEnabled="{Binding SelectedProfile.DownloadSubtitles}"/>

                <Separator/>

                <TextBlock Text="Advanced Options" FontWeight="Bold"/>
                <TextBox Text="{Binding SelectedProfile.Format}"
                         Watermark="yt-dlp format string (leave empty for auto)"
                         TextWrapping="Wrap"/>

                <TextBox Text="{Binding SelectedProfile.FileNameTemplate}"
                         Watermark="File name template (e.g., %(title)s-%(id)s.%(ext)s)"/>

                <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Spacing="10">
                    <Button Content="Save" Command="{Binding SaveProfileCommand}"/>
                    <Button Content="Delete"
                            Command="{Binding DeleteProfileCommand}"
                            IsEnabled="{Binding !SelectedProfile.IsBuiltIn}"/>
                    <Button Content="Duplicate" Command="{Binding DuplicateProfileCommand}"/>
                </StackPanel>
            </StackPanel>
        </ScrollViewer>
    </Grid>
</Window>
```

**Performance Targets**:
- Profile load time: <10ms
- Profile conversion to yt-dlp options: <5ms
- No impact on download performance

**Dependencies**:
- None

**Estimated Complexity**: Medium
- Implementation: 10 hours
- Database schema: 2 hours
- UI components: 8 hours
- Testing: 4 hours
- Documentation: 2 hours
- Total: 26 hours (~3-4 days)

**Testing Strategy**:
```csharp
[Fact]
public async Task CreateProfileAsync_ValidProfile_ShouldSaveToDatabase()
{
    // Arrange
    var service = CreateDownloadProfileService();
    var profile = new DownloadProfile
    {
        Name = "Test Profile",
        Description = "Test description",
        Format = "best"
    };

    // Act
    var created = await service.CreateProfileAsync(profile);

    // Assert
    Assert.NotEqual(0, created.Id);
    var fromDb = await _dbContext.DownloadProfiles.FindAsync(created.Id);
    Assert.NotNull(fromDb);
    Assert.Equal("Test Profile", fromDb.Name);
}

[Fact]
public void ConvertToYtDlpOptions_1080pProfile_ShouldGenerateCorrectOptions()
{
    // Arrange
    var service = CreateDownloadProfileService();
    var profile = new DownloadProfile
    {
        VideoQuality = "1080",
        AudioQuality = "192",
        EmbedThumbnail = true
    };

    // Act
    var options = service.ConvertToYtDlpOptions(profile);

    // Assert
    Assert.Contains("1080", options.Format);
    Assert.True(options.EmbedThumbnail);
}

[Fact]
public async Task SeedBuiltInProfilesAsync_FirstRun_ShouldCreate5Profiles()
{
    // Test built-in profile seeding
}

[Fact]
public async Task DeleteProfileAsync_BuiltInProfile_ShouldThrowException()
{
    // Test that built-in profiles cannot be deleted
}
```

---

## 4. Implementation Roadmap

### 4.1 Sprint 1: Infrastructure (Week 1-2)
**Goal**: Establish logging and error handling foundation

#### Tasks
1. **Logging System** (3.1)
   - [ ] Install Serilog NuGet packages
   - [ ] Create `ILoggingService` interface and implementation
   - [ ] Configure Serilog with file and console sinks
   - [ ] Replace Console.WriteLine throughout codebase
   - [ ] Add log level configuration to Settings
   - [ ] Test logging in all services
   - [ ] Add "View Logs" menu item
   - **Duration**: 2 days
   - **Assignee**: Backend Developer

2. **Error Handling System** (3.2)
   - [ ] Create `IErrorHandlingService` interface
   - [ ] Implement error categorization
   - [ ] Create ErrorDialog UI component
   - [ ] Implement automatic recovery for common errors
   - [ ] Add error logging to database
   - [ ] Integrate with logging system
   - [ ] Add error report generation
   - [ ] Test with various error scenarios
   - **Duration**: 3 days
   - **Assignee**: Backend Developer + UI Developer

3. **Integration & Testing**
   - [ ] Update all services to use logging
   - [ ] Update all try-catch blocks to use error handling
   - [ ] Write unit tests for logging and error handling
   - [ ] Manual testing with error scenarios
   - [ ] Code review and cleanup
   - **Duration**: 2 days
   - **Assignee**: Team

**Sprint Deliverable**: Robust logging and error handling in place across entire application

---

### 4.2 Sprint 2: Download Queue Enhancement (Week 3-4)
**Goal**: Persistent queue with advanced management

#### Tasks
1. **Persistent Queue Database** (3.3)
   - [ ] Create DownloadQueue table migration
   - [ ] Update Video entity with QueuePosition
   - [ ] Create `IDownloadQueueService` interface
   - [ ] Implement queue persistence logic
   - [ ] Implement queue restoration on startup
   - [ ] Test with app restart scenarios
   - **Duration**: 3 days
   - **Assignee**: Backend Developer

2. **Queue Management Features**
   - [ ] Implement pause/resume for individual items
   - [ ] Implement pause all/resume all
   - [ ] Implement queue reordering (drag-drop)
   - [ ] Implement clear completed
   - [ ] Implement priority system
   - [ ] Add queue statistics (remaining time, total size)
   - **Duration**: 3 days
   - **Assignee**: Backend Developer

3. **Queue UI**
   - [ ] Create QueuePanel view component
   - [ ] Add queue item context menu
   - [ ] Add drag-drop reordering support
   - [ ] Add queue status indicators
   - [ ] Add bulk operation buttons
   - [ ] Test UI responsiveness with large queues
   - **Duration**: 3 days
   - **Assignee**: UI Developer

4. **Integration & Testing**
   - [ ] Integration tests with DownloadService
   - [ ] Test queue persistence across restarts
   - [ ] Test concurrent operations
   - [ ] Performance testing with 1000+ queue items
   - [ ] Code review and documentation
   - **Duration**: 1 day
   - **Assignee**: Team

**Sprint Deliverable**: Fully functional persistent download queue with advanced management features

---

### 4.3 Sprint 3: Advanced Search (Week 5-6)
**Goal**: Fast full-text search with advanced filtering

#### Tasks
1. **FTS5 Database Setup** (3.4)
   - [ ] Create VideoSearchIndex virtual table
   - [ ] Create FTS5 sync triggers
   - [ ] Create SavedSearches table
   - [ ] Create SearchHistory table
   - [ ] Migrate existing videos to FTS5 index
   - [ ] Test FTS5 index performance
   - **Duration**: 2 days
   - **Assignee**: Database Expert

2. **Search Service Implementation**
   - [ ] Create `ISearchService` interface
   - [ ] Implement FTS5 query generation
   - [ ] Implement search with filters
   - [ ] Implement result highlighting
   - [ ] Implement search suggestions
   - [ ] Implement saved searches
   - [ ] Test search accuracy and relevance
   - **Duration**: 4 days
   - **Assignee**: Backend Developer

3. **Search UI**
   - [ ] Create advanced search panel
   - [ ] Add search suggestions dropdown
   - [ ] Add filter controls (date, size, duration, tags)
   - [ ] Add saved searches sidebar
   - [ ] Add result highlighting
   - [ ] Test UI responsiveness
   - **Duration**: 3 days
   - **Assignee**: UI Developer

4. **Performance Optimization**
   - [ ] Profile search performance with 100k videos
   - [ ] Optimize FTS5 queries
   - [ ] Add search result caching
   - [ ] Add search analytics
   - **Duration**: 2 days
   - **Assignee**: Performance Expert

5. **Testing & Documentation**
   - [ ] Unit tests for search service
   - [ ] Integration tests with large datasets
   - [ ] Performance benchmarks
   - [ ] User documentation for search syntax
   - [ ] Code review
   - **Duration**: 1 day
   - **Assignee**: Team

**Sprint Deliverable**: Lightning-fast full-text search with advanced filtering and <100ms response time

---

### 4.4 Sprint 4: Download Profiles (Week 7)
**Goal**: Quality presets for common download scenarios

#### Tasks
1. **Profile Database & Service** (3.5)
   - [ ] Create DownloadProfiles table
   - [ ] Create profile link tables (ChannelProfiles, PlaylistProfiles)
   - [ ] Create `IDownloadProfileService` interface
   - [ ] Implement profile CRUD operations
   - [ ] Implement profile-to-yt-dlp-options conversion
   - [ ] Seed built-in profiles
   - [ ] Test profile application to downloads
   - **Duration**: 2 days
   - **Assignee**: Backend Developer

2. **Profile Management UI**
   - [ ] Create ProfileManager window
   - [ ] Add profile editor form
   - [ ] Add profile selector in Add Download dialog
   - [ ] Add profile selector in subscription settings
   - [ ] Test profile creation/editing
   - **Duration**: 2 days
   - **Assignee**: UI Developer

3. **Integration & Testing**
   - [ ] Integrate profiles with DownloadService
   - [ ] Test all built-in profiles
   - [ ] Test custom profile creation
   - [ ] Test per-subscription profiles
   - [ ] User documentation for profiles
   - [ ] Code review
   - **Duration**: 1 day
   - **Assignee**: Team

**Sprint Deliverable**: Full download profile system with 5 built-in profiles and custom profile creation

---

### 4.5 Sprint 5: Polish & Documentation (Week 8)
**Goal**: Testing, bug fixing, and documentation

#### Tasks
1. **Testing**
   - [ ] Increase test coverage to 80%+
   - [ ] Integration testing for all new features
   - [ ] Performance testing (startup time, memory usage, search speed)
   - [ ] UI testing with large datasets
   - [ ] Cross-platform testing (Windows/Linux/macOS)
   - **Duration**: 3 days
   - **Assignee**: QA + Team

2. **Bug Fixing**
   - [ ] Fix bugs found in testing
   - [ ] Address technical debt
   - [ ] Code cleanup and refactoring
   - [ ] Performance optimization
   - **Duration**: 2 days
   - **Assignee**: Team

3. **Documentation**
   - [ ] Update README with new features
   - [ ] Write user guide
   - [ ] Write API documentation
   - [ ] Update ROADMAP progress
   - [ ] Create release notes
   - **Duration**: 2 days
   - **Assignee**: Documentation Lead

4. **Phase 1 Completion**
   - [ ] Final code review
   - [ ] Final testing
   - [ ] Create release candidate
   - [ ] Update version to 0.2.0-beta
   - **Duration**: 1 day
   - **Assignee**: Team

**Sprint Deliverable**: Phase 1 complete and ready for beta release

---

## 5. Technical Debt & Improvements

### 5.1 High Priority Technical Debt

#### 1. Logging Infrastructure
**Current State**: Console.WriteLine scattered throughout
**Target State**: Structured logging with Serilog
**Impact**: Cannot debug production issues effectively
**Effort**: 2 days
**Status**: Scheduled for Sprint 1

#### 2. Service Lifetime Management
**Current State**: Some services created with `new` operator
**Target State**: All services registered in DI container
**Impact**: Memory leaks, tight coupling
**Effort**: 1 day
**Locations**:
- `LibraryViewModel` constructor: `new MakeItOfflineDbContext()`
- `DownloadService` constructor: `new YoutubeDL()`

#### 3. Error Handling
**Current State**: Silent failures, no user feedback
**Target State**: User-facing error dialogs with recovery options
**Impact**: Poor user experience, lost downloads
**Effort**: 3 days
**Status**: Scheduled for Sprint 1

#### 4. Cancellation Support
**Current State**: Limited CancellationToken usage
**Target State**: All async operations support cancellation
**Impact**: Cannot cancel long-running operations
**Effort**: 2 days
**Locations**:
- `SubscriptionService.CheckChannelForNewVideosAsync`
- `TartubeImportService.ImportAsync`
- `DownloadService.DownloadVideoAsync`

#### 5. Progress Reporting Consistency
**Current State**: Inconsistent progress reporting patterns
**Target State**: Standardized `IProgress<T>` usage
**Impact**: Inconsistent UI updates
**Effort**: 1 day

### 5.2 Medium Priority Improvements

#### 1. Configuration Validation
**Issue**: Settings can contain invalid paths/values
**Solution**: Add validation to SettingsService
**Effort**: 4 hours
**Locations**:
- yt-dlp path validation
- FFmpeg path validation
- Download folder validation
- Max concurrent downloads range check

#### 2. Database Migration Strategy
**Issue**: No documented migration process
**Solution**: Create migration guide and scripts
**Effort**: 4 hours
**Deliverables**:
- docs/DATABASE-MIGRATIONS.md
- Migration rollback scripts
- Database backup/restore tools

#### 3. Performance Profiling
**Issue**: No performance baselines established
**Solution**: Create performance benchmarks
**Effort**: 8 hours
**Metrics**:
- Startup time measurement
- Memory profiling
- Database query performance
- Search performance
- UI render time

#### 4. Code Documentation
**Issue**: Incomplete XML comments
**Solution**: Add XML docs to all public APIs
**Effort**: 8 hours
**Locations**:
- Service interfaces
- ViewModels
- Repository interfaces
- Data models

### 5.3 Low Priority Refactoring

#### 1. Large File Splitting
**Files**:
- `SubscriptionService.cs` (529 lines) → Split into ChannelSubscriptionService + PlaylistSubscriptionService
- `LibraryViewModel.cs` (374 lines) → Extract search logic to SearchViewModel

#### 2. Magic Numbers Elimination
**Constants to Extract**:
- `PageSize = 50` → `LibraryConstants.DefaultPageSize`
- `SearchDebounce = 300ms` → `SearchConstants.DebounceDelay`
- `MaxRetries = 3` → `DownloadConstants.MaxRetryAttempts`
- `CacheSize = 10MB` → `DatabaseConstants.CacheSizeBytes`

#### 3. Nullable Reference Warnings
**Action**: Enable nullable reference types project-wide
**Effort**: 4 hours

#### 4. Resource Cleanup
**Action**: Add IDisposable implementations
**Locations**:
- `DownloadService` (YoutubeDL instance)
- `DatabaseService` (DbContext)
- `ThumbnailCacheService` (memory cache)

---

## Summary

### Phase 1 Status: 75% Complete

#### Completed (75%)
- ✅ Database layer with EF Core
- ✅ Download functionality with queue
- ✅ Video library browser
- ✅ Subscription system (channels/playlists)
- ✅ Tartube import (full implementation)
- ✅ UI testing infrastructure
- ✅ Settings persistence

#### Remaining (25%)
- 🚧 Comprehensive logging system
- 🚧 Error handling & user feedback
- 🚧 Persistent download queue
- 🚧 Full-text search (FTS5)
- 🚧 Download profiles

### Timeline: 8 Weeks

**Sprint 1-2**: Logging, Error Handling, Persistent Queue (4 weeks)
**Sprint 3**: Advanced Search (2 weeks)
**Sprint 4**: Download Profiles (1 week)
**Sprint 5**: Polish & Testing (1 week)

### Success Metrics

#### Performance Targets
- ✅ Database optimized for 100k+ videos
- ✅ Paged loading implemented
- ⏳ Startup time: <2s (not measured yet)
- ⏳ Memory usage: <200MB idle (not measured yet)
- ⏳ Search: <100ms (to be implemented)

#### Code Quality
- ✅ 78% test coverage (target: 80%+)
- ✅ 205 passing tests
- ⏳ Zero critical bugs (need production testing)
- ⏳ Full XML documentation (incomplete)

#### Features
- 7 out of 12 Phase 1 features complete (58%)
- 5 remaining features prioritized and specified
- All features have detailed architecture and testing strategy

### Next Steps

1. **Immediate**: Review and approve architecture
2. **Week 1**: Start Sprint 1 (Logging & Error Handling)
3. **Week 3**: Start Sprint 2 (Persistent Queue)
4. **Week 5**: Start Sprint 3 (Advanced Search)
5. **Week 7**: Start Sprint 4 (Download Profiles)
6. **Week 8**: Sprint 5 (Polish & Release)

---

**Document Owner**: Software Architect
**Last Updated**: 2025-10-13
**Next Review**: End of Sprint 1
