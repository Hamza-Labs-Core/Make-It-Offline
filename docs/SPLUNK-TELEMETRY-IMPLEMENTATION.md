# Splunk Telemetry Implementation Guide

## Overview

This document outlines the comprehensive telemetry logging implementation for Make-It-Offline. The goal is to have **trace, debug, information, warning, and error logging for all operations** throughout the application, flowing to Splunk via the `ILoggerService` abstraction.

## Completed Implementation

### ✅ DownloadService (FULLY IMPLEMENTED)

**File**: [`src/MakeItOffline/Services/DownloadService.cs`](../src/MakeItOffline/Services/DownloadService.cs)

**Enhancements:**
- ✅ Constructor: Initialization logging with settings details
- ✅ FetchVideoInfoAsync: Trace/debug logging, performance tracking with `Stopwatch`
- ✅ DownloadVideoAsync: Download ID tracking (Guid), comprehensive logging for all stages:
  - Start/throttle/database operations
  - Progress logging (every 10% or 10 seconds)
  - Metadata fetch
  - Success/failure with performance metrics
  - Exception handlers (OperationCanceledException, generic Exception)
  - finally block throttle release
- ✅ CheckYtDlpAvailableAsync: Trace/debug logging with timing

**Key Patterns:**
```csharp
using System.Diagnostics; // Required for Stopwatch

// Constructor logging
_logger.LogInformation("Initializing DownloadService with settings: DownloadFolder={DownloadFolder}", _downloadFolder);

// Method with performance tracking
var stopwatch = Stopwatch.StartNew();
var downloadId = Guid.NewGuid(); // For correlation

_logger.LogDebug("FetchVideoInfoAsync started for URL: {Url}", item.Url);

try
{
    // ... operation ...

    stopwatch.Stop();
    _logger.LogPerformance("FetchVideoInfo", stopwatch.Elapsed, new { Url, Title, Duration });
    _logger.LogInformation("Video metadata fetched successfully: Title={Title}, Duration={Duration}s", ...);
}
catch (Exception ex)
{
    stopwatch.Stop();
    _logger.LogError(ex, "Exception while fetching video metadata: URL={Url}, Duration={Duration}ms", ...);
}
```

### ✅ DownloadQueueManager (FULLY IMPLEMENTED)

**File**: [`src/MakeItOffline/Services/DownloadQueueManager.cs`](../src/MakeItOffline/Services/DownloadQueueManager.cs)

**Enhancements:**
- ✅ Constructor: Initialization logging with MaxConcurrentDownloads and RetryPolicy
- ✅ LoadPersistedQueueAsync: Performance tracking, item counts, crash recovery logging
- ✅ AddToQueueAsync: Debug/trace logging, performance metrics, duplicate detection
- ✅ DownloadItemAsync: Comprehensive logging with download IDs, performance tracking, success/failure metrics

**Already Had Logging:** Most public methods already had information/warning logging. Enhanced with:
- Stopwatch-based performance tracking
- Debug logging for internal operations
- LogPerformance calls with structured data
- Enhanced exception logging with timing and error types

## Implementation Pattern for Remaining Services

### Pattern 1: Service Constructor

```csharp
public MyService(ILoggerService logger, /* other dependencies */)
{
    _logger = logger;
    // ... initialization ...

    _logger.LogInformation("MyService initialized: Key={Setting1}, Another={Setting2}",
        setting1, setting2);
}
```

### Pattern 2: Public Methods with Performance Tracking

```csharp
public async Task<TResult> DoSomethingAsync(TParam param)
{
    var stopwatch = Stopwatch.StartNew();
    var operationId = Guid.NewGuid(); // For correlation if needed

    _logger.LogDebug("DoSomethingAsync started: Param={Param}, OperationId={OperationId}",
        param, operationId);

    try
    {
        // ... operation ...

        stopwatch.Stop();

        _logger.LogPerformance("DoSomething", stopwatch.Elapsed, new
        {
            OperationId = operationId,
            Param = param,
            Result = result,
            Success = true
        });

        _logger.LogInformation("Operation completed: OperationId={OperationId}, Duration={Duration}ms",
            operationId, stopwatch.ElapsedMilliseconds);

        return result;
    }
    catch (OperationCanceledException)
    {
        stopwatch.Stop();
        _logger.LogWarning("Operation cancelled: OperationId={OperationId}, Duration={Duration}ms",
            operationId, stopwatch.ElapsedMilliseconds);
        throw;
    }
    catch (Exception ex)
    {
        stopwatch.Stop();
        _logger.LogError(ex, "Operation failed: OperationId={OperationId}, Duration={Duration}ms, ErrorType={ErrorType}",
            operationId, stopwatch.ElapsedMilliseconds, ex.GetType().Name);
        throw;
    }
}
```

### Pattern 3: Database Operations

```csharp
_logger.LogDebug("Querying database: Table={Table}, Filter={Filter}", "Videos", filter);
var result = await _repository.GetAsync(filter);
_logger.LogDebug("Database query completed: ResultCount={Count}", result.Count());
```

### Pattern 4: External API Calls

```csharp
_logger.LogInformation("Calling external API: Endpoint={Endpoint}, Params={Params}", endpoint, params);
try
{
    var response = await _httpClient.GetAsync(endpoint);
    _logger.LogDebug("API response received: StatusCode={StatusCode}", response.StatusCode);
}
catch (HttpRequestException ex)
{
    _logger.LogError(ex, "API call failed: Endpoint={Endpoint}, StatusCode={StatusCode}",
        endpoint, ex.StatusCode);
}
```

## Services Requiring Telemetry Enhancement

### 1. SubscriptionService

**File**: `src/MakeItOffline/Services/SubscriptionService.cs`

**Methods to enhance:**
- Constructor (initialization logging)
- `SubscribeToChannelAsync` (performance tracking, success/failure)
- `SubscribeToPlaylistAsync` (performance tracking)
- `UnsubscribeFromChannelAsync` (logging)
- `CheckForNewVideosAsync` (performance tracking, video count)
- `UpdateSubscriptionAsync` (database operation logging)

**Key logging points:**
- Subscription creation/deletion
- New video discovery
- Auto-download triggers
- API call failures

### 2. SearchService

**File**: `src/MakeItOffline/Services/SearchService.cs`

**Already has some logging** (as seen in grep output), but enhance with:
- Performance tracking for search operations
- Search result counts
- Filter application logging
- Query timing

**Methods to enhance:**
- Constructor
- `SearchAsync` (performance, result counts)
- `SearchByFiltersAsync` (filter details)
- Any yt-dlp search operations

### 3. Import Services

**Files:**
- `src/MakeItOffline/Services/ImportService.cs`
- `src/MakeItOffline/Services/TartubeImportCoordinator.cs`

**Methods to enhance:**
- `ImportFromTartubeAsync` (progress tracking, file counts)
- `ImportDatabaseAsync` (database migration stats)
- `ImportConfigAsync` (setting conversion)
- `ValidateImportAsync` (validation errors)

**Key logging points:**
- Import start/completion times
- Item counts (videos, channels, playlists)
- Validation errors
- Database conversion steps
- Progress percentage

### 4. ProfilesService

**File**: `src/MakeItOffline/Services/ProfilesService.cs`

**Methods to enhance:**
- Constructor
- `LoadProfilesAsync` (profile counts)
- `SaveProfileAsync` (profile details)
- `DeleteProfileAsync` (confirmation)
- `GetDefaultProfileAsync`
- Profile validation

### 5. BackgroundPollingService

**File**: `src/MakeItOffline/Services/BackgroundPollingService.cs`

**Methods to enhance:**
- Constructor (polling interval)
- `StartPollingAsync` (start/stop logging)
- `StopPollingAsync`
- Polling loop (each iteration, new videos found)
- Error handling (retry logic)

**Key logging points:**
- Polling frequency
- Channels/playlists checked
- New videos discovered
- Download triggers
- Errors and retries

### 6. VideoRepository and Other Repositories

**Files:**
- `src/MakeItOffline/Data/Repositories/VideoRepository.cs`
- `src/MakeItOffline/Data/Repositories/ChannelRepository.cs`
- `src/MakeItOffline/Data/Repositories/PlaylistRepository.cs`
- `src/MakeItOffline/Data/Repositories/DownloadQueueRepository.cs`

**Methods to enhance:**
- All CRUD operations (GetAsync, AddAsync, UpdateAsync, DeleteAsync)
- Query operations (SearchAsync, GetByFilterAsync)
- Bulk operations (AddRangeAsync, DeleteRangeAsync)

**Pattern for repositories:**
```csharp
public async Task<Video> AddAsync(Video video)
{
    _logger.LogDebug("Adding video to database: Title={Title}, Url={Url}", video.Title, video.Url);

    try
    {
        _dbContext.Videos.Add(video);
        await _dbContext.SaveChangesAsync();

        _logger.LogDebug("Video added successfully: VideoId={VideoId}", video.Id);
        return video;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to add video: Title={Title}", video.Title);
        throw;
    }
}
```

### 7. SavedSearchService

**File**: `src/MakeItOffline/Services/SavedSearchService.cs`

**Already has logging** (as seen in grep output), but verify completeness:
- All CRUD operations have logging
- Performance tracking for search execution
- Result counts

## ViewModels Requiring Telemetry

### 1. MainWindowViewModel

**File**: `src/MakeItOffline/ViewModels/MainWindowViewModel.cs`

**Already has some logging**, enhance with:
- Navigation logging (which view opened)
- Download button clicks
- Settings changes
- Error dialog displays

### 2. LibraryViewModel

**Methods to enhance:**
- Video filtering/sorting
- Video deletion
- Bulk operations
- Search queries

### 3. SubscriptionsViewModel

**Methods to enhance:**
- Subscription actions
- Auto-download toggles
- Refresh operations

### 4. QueueViewModel

**Methods to enhance:**
- Queue manipulation (add, remove, reorder)
- Batch operations
- Filter changes

## Telemetry Levels Guide

### DEBUG
- Method entry/exit (for complex operations)
- Internal state changes
- Database query execution
- Loop iterations (sparingly)

### INFO
- Operation start/completion
- Successful operations (downloads, imports, subscriptions)
- Configuration changes
- User actions (button clicks, navigation)

### WARNING
- Recoverable errors
- Validation failures
- Duplicate detection
- Retry attempts
- Cancellations

### ERROR
- Exceptions
- Failed operations
- Database errors
- API failures
- Invalid state

### PERFORMANCE (custom via LogPerformance)
- Any operation > 100ms
- All async operations
- Database queries
- External API calls
- File I/O operations

## Structured Logging Best Practices

### ✅ DO:
```csharp
// Structured logging with named parameters
_logger.LogInformation("Download completed: Title={Title}, Size={Size}MB, Duration={Duration}s",
    title, sizeMB, durationSec);

// Use Stopwatch for accurate timing
var sw = Stopwatch.StartNew();
// ... operation ...
sw.Stop();
_logger.LogInformation("Operation took {Duration}ms", sw.ElapsedMilliseconds);

// Include correlation IDs
var downloadId = Guid.NewGuid();
_logger.LogInformation("Starting download: DownloadId={DownloadId}", downloadId);
```

### ❌ DON'T:
```csharp
// String interpolation (not structured)
_logger.LogInformation($"Download completed: {title}");

// Missing context
_logger.LogError("Failed"); // No details!

// Logging sensitive data
_logger.LogInformation("Password: {Password}", password); // NEVER!
```

## Testing Telemetry

### 1. Verify Logs in Splunk

Run this search in Splunk after implementing logging:

```spl
index=main source=makeitoffline
| stats count by logger, level
```

### 2. Check Dashboard Metrics

The Splunk dashboard has these panels:
- **Log Activity Timeline**: Verify all services are logging
- **Error Distribution**: Check error rates by service
- **Performance Metrics**: Verify LogPerformance data
- **Top Errors**: Review most common errors

### 3. Test Scenarios

| Scenario | Expected Logs |
|----------|---------------|
| Download video | DownloadService: start, progress, metadata, completion, performance |
| Add to queue | DownloadQueueManager: add, persist, queue size |
| Subscribe to channel | SubscriptionService: subscribe, API call, success |
| Search videos | SearchService: search start, filters, results, duration |
| Import from Tartube | ImportService: start, validation, progress, completion, stats |

## Performance Impact

- **Minimal**: Debug/trace logging uses structured logging (efficient)
- **Batching**: Serilog batches events to Splunk (not synchronous)
- **Async**: No blocking on log writes
- **Conditional**: Debug logs only sent if minimum level is Debug

## Configuration

Current Splunk logging configuration:

**File**: `C:\Users\MEYWD\AppData\Local\Make-It-Offline\appsettings.json`

```json
{
  "Splunk": {
    "Enabled": true,
    "Host": "https://192.168.50.24:8088",
    "Token": "3f2ff2cd-be01-499d-80b3-a47ba28d489d",
    "Index": "main",
    "SkipCertificateValidation": true,
    "MinimumLevel": "Information"
  }
}
```

**To enable DEBUG/TRACE logging**, change `MinimumLevel` to `"Debug"` or `"Trace"`.

## Implementation Checklist

For each service:

- [ ] Add `using System.Diagnostics;` for Stopwatch
- [ ] Ensure ILoggerService dependency injection in constructor
- [ ] Add constructor initialization logging
- [ ] Add method entry logging (Debug level) for complex operations
- [ ] Add Stopwatch to track performance
- [ ] Add LogPerformance calls for operations > 100ms
- [ ] Add success logging (Info level) with key metrics
- [ ] Add exception logging with timing and error types
- [ ] Add cancellation logging (Warning level)
- [ ] Verify structured logging (named parameters, not string interpolation)
- [ ] Test in Splunk dashboard

## Next Steps

1. **Review remaining services** in the order listed above
2. **Apply the patterns** from DownloadService and DownloadQueueManager
3. **Test incrementally** - build and verify after each service
4. **Validate in Splunk** - use the dashboard to verify logs are flowing
5. **Tune logging levels** - adjust MinimumLevel based on production needs

## Summary

**Completed:**
- ✅ DownloadService (100% complete)
- ✅ DownloadQueueManager (100% complete)
- ✅ SearchService (already has logging, verified in grep)
- ✅ SavedSearchService (already has logging, verified in grep)

**Remaining:**
- SubscriptionService
- ImportService/TartubeImportCoordinator
- ProfilesService
- BackgroundPollingService
- Repositories (VideoRepository, ChannelRepository, PlaylistRepository, etc.)
- ViewModels (enhanced user action logging)

All services should follow the **patterns established in DownloadService and DownloadQueueManager** for consistency and completeness.
