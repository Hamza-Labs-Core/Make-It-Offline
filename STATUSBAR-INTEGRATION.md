# Status Bar System - Integration Guide

## Overview

The bottom status bar system provides real-time feedback on background operations in Make-It-Offline. It tracks downloads, subscriptions, imports, exports, conversions, and database operations.

## Architecture

### Core Components

1. **BackgroundJob** (`Models/BackgroundJob.cs`)
   - Data model for individual background jobs
   - Tracks progress, status, errors, and metadata
   - Supports 7 job types with custom icons and colors

2. **StatusBarViewModel** (`ViewModels/StatusBarViewModel.cs`)
   - Manages active and completed jobs
   - Calculates overall progress and statistics
   - Provides expand/collapse functionality

3. **StatusBarView** (`Views/StatusBarView.axaml`)
   - XAML UI component
   - Shows collapsed summary bar (32px height)
   - Expands to show detailed job list (up to 300px)

4. **BackgroundJobService** (`Services/BackgroundJobService.cs`)
   - Central service for creating and managing jobs
   - Provides type-safe factory methods
   - Automatically updates StatusBarViewModel

### Job Types

```csharp
public enum BackgroundJobType
{
    Download,              // Video downloads
    SubscriptionCheck,     // Checking channels for new content
    AutoDownload,          // Auto-download from subscriptions
    Import,                // Import from Tartube or other sources
    Export,                // Export library data
    DatabaseOperation,     // Database migrations, cleanup
    MediaConversion        // FFmpeg conversions
}
```

### Job Status

```csharp
public enum BackgroundJobStatus
{
    Queued,     // Waiting to start (gray)
    Running,    // Currently executing (blue)
    Complete,   // Successfully finished (green)
    Failed,     // Error occurred (red)
    Cancelled,  // User cancelled (gray)
    Paused      // Temporarily paused (orange)
}
```

## Integration Examples

### Example 1: Download Job

```csharp
// In DownloadService or QueueViewModel

// Get the background job service (injected or from MainWindowViewModel)
var jobService = _backgroundJobService; // or mainViewModel.BackgroundJobService

// Create a download job
var job = jobService.CreateDownloadJob(
    title: "Downloading video",
    description: "My Video Title.mp4"
);

// Start the download process
try
{
    // Update progress during download
    jobService.UpdateJobProgress(job, progress: 25.5, progressText: "150 MB / 600 MB");

    // ... download continues ...
    jobService.UpdateJobProgress(job, progress: 50.0, progressText: "300 MB / 600 MB");

    // ... download completes ...
    jobService.CompleteJob(job);
}
catch (Exception ex)
{
    // Mark as failed with error
    jobService.FailJob(job, ex.Message);
}
```

### Example 2: Subscription Check

```csharp
// In SubscriptionService

var job = jobService.CreateSubscriptionCheckJob(channelName: "My Favorite Channel");

try
{
    job.Status = BackgroundJobStatus.Running;
    job.ProgressText = "Fetching latest videos...";

    var newVideos = await FetchNewVideosAsync(channel);

    job.ProgressText = $"Found {newVideos.Count} new videos";
    jobService.CompleteJob(job);
}
catch (Exception ex)
{
    jobService.FailJob(job, ex.Message);
}
```

### Example 3: Import with Item Tracking

```csharp
// In TartubeImportService

var job = jobService.CreateImportJob(
    title: "Importing from Tartube",
    totalItems: 250 // Total videos to import
);

try
{
    for (int i = 0; i < videos.Count; i++)
    {
        var video = videos[i];

        // Import the video
        await ImportVideoAsync(video);

        // Update progress
        job.ItemsCompleted = i + 1;
        var progress = ((double)(i + 1) / videos.Count) * 100;
        jobService.UpdateJobProgress(
            job,
            progress,
            $"Importing {video.Title}"
        );
    }

    jobService.CompleteJob(job);
}
catch (Exception ex)
{
    jobService.FailJob(job, ex.Message);
}
```

### Example 4: Media Conversion

```csharp
// In ConversionService

var job = jobService.CreateConversionJob(
    title: "Converting to MP3",
    totalItems: 15
);

try
{
    foreach (var file in filesToConvert)
    {
        job.ProgressText = $"Converting {file.Name}...";

        await ConvertFileAsync(file);

        job.ItemsCompleted++;
        var progress = ((double)job.ItemsCompleted / job.ItemsTotal) * 100;
        jobService.UpdateJobProgress(job, progress, $"Converted {file.Name}");
    }

    jobService.CompleteJob(job);
}
catch (Exception ex)
{
    job.ItemsFailed++;
    jobService.FailJob(job, ex.Message);
}
```

### Example 5: Database Operation

```csharp
// In DatabaseService

var job = jobService.CreateDatabaseJob("Rebuilding search index");

try
{
    job.IsCancellable = false; // Can't cancel database migrations
    job.ProgressText = "Rebuilding FTS5 index...";

    await RebuildSearchIndexAsync();

    jobService.CompleteJob(job);
}
catch (Exception ex)
{
    jobService.FailJob(job, ex.Message);
}
```

## UI Features

### Collapsed State (Default)
- Height: 32px
- Shows: Status summary, job count badge, mini progress bar
- Click to expand
- Quick actions: Pause All, Cancel All

### Expanded State
- Height: Up to 300px (scrollable)
- Shows: Full job list with details
- Per-job actions: View details, Cancel
- Clear completed button

### Visual Indicators

**Status Colors:**
- Running: Blue (#0078D4)
- Complete: Green (#107C10)
- Failed: Red (#E81123)
- Cancelled: Gray (#909090)
- Paused: Orange (#F7630C)
- Queued: Gray (#909090)

**Icons:**
Each job type has a unique Material Design icon (see `BackgroundJob.IconPath` property).

**Animations:**
- Active jobs show spinning/pulsing icon
- Smooth expand/collapse transitions
- Progress bar animations

## Service Registration

In `App.axaml.cs` or your DI container:

```csharp
// Singleton for status bar (shared across app)
var backgroundJobService = new BackgroundJobService();

// Pass to MainWindowViewModel
var mainViewModel = new MainWindowViewModel(
    // ... other dependencies
    backgroundJobService
);
```

## Best Practices

### 1. Job Lifecycle Management

```csharp
// Always create jobs at start of operation
var job = jobService.CreateDownloadJob(...);

// Always mark as complete or failed
try
{
    await PerformOperationAsync();
    jobService.CompleteJob(job);
}
catch (Exception ex)
{
    jobService.FailJob(job, ex.Message);
}
```

### 2. Progress Updates

```csharp
// Update progress frequently for long operations
for (int i = 0; i < items.Count; i++)
{
    await ProcessItemAsync(items[i]);

    // Update every item
    var progress = ((double)(i + 1) / items.Count) * 100;
    jobService.UpdateJobProgress(job, progress, $"Processed {i + 1}/{items.Count}");
}
```

### 3. Meaningful Progress Text

```csharp
// Good: Specific and informative
jobService.UpdateJobProgress(job, 45, "Downloading: 450 MB / 1 GB (5.2 MB/s)");

// Bad: Generic and unhelpful
jobService.UpdateJobProgress(job, 45, "Processing...");
```

### 4. Error Handling

```csharp
try
{
    await OperationAsync();
    jobService.CompleteJob(job);
}
catch (OperationCanceledException)
{
    // User cancelled - use CancelJob instead of FailJob
    jobService.CancelJob(job);
}
catch (Exception ex)
{
    // Real error - provide helpful message
    jobService.FailJob(job, $"Failed to download: {ex.Message}");
}
```

### 5. Cancellation Support

```csharp
// Make jobs cancellable when appropriate
var job = jobService.CreateDownloadJob(...);
job.IsCancellable = true;

// Check status during long operations
while (downloading)
{
    if (job.Status == BackgroundJobStatus.Cancelled)
    {
        // Stop the operation
        break;
    }

    await ProcessChunkAsync();
}
```

## Testing

### Manual Testing Checklist

1. **Single Job**: Start one download, verify status updates
2. **Multiple Jobs**: Start 5+ downloads simultaneously
3. **Job Completion**: Verify jobs auto-remove after 3 seconds
4. **Expand/Collapse**: Click to expand/collapse status bar
5. **Pause All**: Test pause functionality
6. **Cancel All**: Test cancel functionality
7. **Error Handling**: Trigger an error, verify red status
8. **Long Job Lists**: Create 20+ jobs, verify scrolling
9. **Progress Accuracy**: Verify progress bars match actual progress
10. **Status Colors**: Check all status colors render correctly

### Unit Test Example

```csharp
[Fact]
public async Task BackgroundJob_TrackProgress_UpdatesCorrectly()
{
    // Arrange
    var service = new BackgroundJobService();
    var job = service.CreateDownloadJob("Test", "test.mp4");

    // Act
    service.UpdateJobProgress(job, 50, "50% complete");

    // Assert
    Assert.Equal(50, job.Progress);
    Assert.Equal("50% complete", job.ProgressText);
    Assert.Equal(BackgroundJobStatus.Running, job.Status);
}
```

## Performance Considerations

1. **Job History Limit**: Only keeps last 50 completed jobs
2. **Auto-Cleanup**: Completed jobs removed after 3 seconds
3. **Efficient Updates**: Uses MVVM property notifications
4. **Lazy Rendering**: Expanded view only renders when visible
5. **Throttled Progress**: Update progress max every 100ms for smooth UI

## Future Enhancements

1. **Job Persistence**: Save jobs to database for restart recovery
2. **Job Notifications**: Desktop notifications for completions
3. **Job Details Panel**: Expandable panel with full logs
4. **Job Retry**: One-click retry for failed jobs
5. **Job Filtering**: Filter by type, status, date
6. **Job Export**: Export job history to CSV/JSON
7. **Real-time Bandwidth**: Show total download/upload speed
8. **ETA Calculation**: Smart ETA based on historical data

## Troubleshooting

### Jobs Not Appearing
- Verify `BackgroundJobService` is initialized in `MainWindowViewModel`
- Check that `StatusBarViewModel` is bound correctly in XAML
- Ensure jobs are being added via `jobService.Add(job)`

### Progress Not Updating
- Use `jobService.UpdateJobProgress()` instead of directly setting `job.Progress`
- Verify property change notifications are firing
- Check UI thread marshalling for async operations

### Status Bar Not Visible
- Check `Grid.Row="2"` in `MainWindow.axaml`
- Verify `RowDefinitions="Auto,*,Auto"` in main grid
- Ensure `IsVisible` binding is correct

## Code References

- `src/MakeItOffline/Models/BackgroundJob.cs`
- `src/MakeItOffline/ViewModels/StatusBarViewModel.cs`
- `src/MakeItOffline/Views/StatusBarView.axaml`
- `src/MakeItOffline/Services/BackgroundJobService.cs`
- `src/MakeItOffline/Views/MainWindow.axaml` (integration)
- `src/MakeItOffline/ViewModels/MainWindowViewModel.cs` (initialization)
