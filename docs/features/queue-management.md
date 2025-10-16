# Queue Management System

## Overview

The Queue Management System is a sophisticated, persistent download queue that manages concurrent operations, prioritizes downloads, and maintains state across application restarts. It's designed to handle hundreds of downloads efficiently while providing fine-grained control over the download process.

## Architecture

```mermaid
graph TD
    A[Queue UI] --> B[QueueViewModel]
    B --> C[DownloadQueueManager]
    C --> D[Queue Persistence Layer]
    D --> E[SQLite Database]

    C --> F[Priority Manager]
    C --> G[Concurrency Controller]
    C --> H[State Manager]

    I[DownloadService] --> C
    J[Auto-Download] --> C

    K[Queue Statistics] --> B
    L[Queue Events] --> B
```

## Core Components

### DownloadQueueManager
**Location**: `/src/MakeItOffline/Services/DownloadQueueManager.cs`

```csharp
public interface IDownloadQueueManager
{
    // Queue operations
    Task<QueueItem> AddToQueueAsync(DownloadItem item);
    Task<IEnumerable<QueueItem>> AddBatchAsync(IEnumerable<DownloadItem> items);
    Task RemoveFromQueueAsync(int id);
    Task ClearQueueAsync();
    Task ClearCompletedAsync();

    // Priority management
    Task SetPriorityAsync(int id, DownloadPriority priority);
    Task MoveInQueueAsync(int id, int newPosition);
    Task MoveToTopAsync(int id);
    Task MoveToBottomAsync(int id);

    // State management
    Task PauseAsync(int id);
    Task ResumeAsync(int id);
    Task CancelAsync(int id);
    Task RetryFailedAsync(int id);

    // Queue persistence
    Task SaveQueueStateAsync();
    Task LoadQueueStateAsync();

    // Statistics
    QueueStatistics GetStatistics();
    event EventHandler<QueueChangedEventArgs> QueueChanged;
}
```

## Queue Item Model

```csharp
public class QueueItem
{
    // Identity
    public int Id { get; set; }
    public string Url { get; set; }
    public string Title { get; set; }

    // Priority & Position
    public DownloadPriority Priority { get; set; } = DownloadPriority.Normal;
    public int Position { get; set; }

    // Status
    public QueueItemStatus Status { get; set; }
    public double ProgressPercentage { get; set; }
    public string? CurrentSpeed { get; set; }
    public TimeSpan? EstimatedTimeRemaining { get; set; }

    // Options
    public DownloadOptions Options { get; set; }
    public int RetryCount { get; set; }
    public string? Error { get; set; }

    // Timestamps
    public DateTime AddedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Relationships
    public int? VideoId { get; set; }
    public Video? Video { get; set; }
}

public enum QueueItemStatus
{
    Queued,
    Downloading,
    Paused,
    Completed,
    Failed,
    Cancelled,
    Retrying
}

public enum DownloadPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}
```

## Queue Operations

### Adding Items

```csharp
public async Task<QueueItem> AddToQueueAsync(DownloadItem item)
{
    // Validate URL
    if (!IsValidUrl(item.Url))
        throw new InvalidOperationException($"Invalid URL: {item.Url}");

    // Check for duplicates
    if (await IsDuplicateAsync(item.Url))
    {
        if (_settings.SkipDuplicates)
            return await GetExistingItemAsync(item.Url);

        if (!_settings.AllowDuplicates)
            throw new DuplicateItemException($"URL already in queue: {item.Url}");
    }

    // Create queue item
    var queueItem = new QueueItem
    {
        Url = item.Url,
        Title = item.Title ?? "Fetching title...",
        Priority = item.Priority,
        Position = await GetNextPositionAsync(item.Priority),
        Status = QueueItemStatus.Queued,
        Options = item.Options,
        AddedAt = DateTime.UtcNow
    };

    // Add to database
    await _repository.AddAsync(queueItem);

    // Raise event
    OnQueueChanged(new QueueChangedEventArgs
    {
        Action = QueueAction.ItemAdded,
        Item = queueItem
    });

    // Start processing if not at max concurrent
    await TryStartNextDownloadAsync();

    return queueItem;
}
```

### Batch Operations

```csharp
public async Task<IEnumerable<QueueItem>> AddBatchAsync(
    IEnumerable<DownloadItem> items,
    BatchOptions options = null)
{
    options ??= BatchOptions.Default;
    var addedItems = new List<QueueItem>();

    using var transaction = await _repository.BeginTransactionAsync();

    try
    {
        foreach (var item in items)
        {
            if (options.SkipInvalid && !IsValidUrl(item.Url))
                continue;

            if (options.SkipDuplicates && await IsDuplicateAsync(item.Url))
                continue;

            var queueItem = await AddToQueueInternalAsync(item);
            addedItems.Add(queueItem);
        }

        await transaction.CommitAsync();
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }

    // Batch event
    OnQueueChanged(new QueueChangedEventArgs
    {
        Action = QueueAction.BatchAdded,
        Items = addedItems
    });

    return addedItems;
}
```

## Priority Management

### Priority-Based Scheduling

```csharp
public class PriorityScheduler
{
    public async Task<QueueItem?> GetNextItemToDownloadAsync()
    {
        // Get items grouped by priority
        var items = await _repository.GetQueuedItemsAsync();

        return items
            .OrderByDescending(i => i.Priority)  // Highest priority first
            .ThenBy(i => i.Position)              // Then by position
            .ThenBy(i => i.AddedAt)               // Then by age
            .FirstOrDefault();
    }

    public int CalculatePosition(DownloadPriority priority)
    {
        return priority switch
        {
            DownloadPriority.Urgent => 0,        // Always first
            DownloadPriority.High => 1000,       // After urgent
            DownloadPriority.Normal => 10000,    // Middle
            DownloadPriority.Low => 100000,      // End
            _ => int.MaxValue
        };
    }
}
```

### Dynamic Priority Adjustment

```csharp
public async Task AdjustPrioritiesAsync()
{
    var items = await _repository.GetAllItemsAsync();

    foreach (var item in items)
    {
        // Age-based boost
        var age = DateTime.UtcNow - item.AddedAt;
        if (age > TimeSpan.FromHours(24) && item.Priority == DownloadPriority.Low)
        {
            item.Priority = DownloadPriority.Normal;
        }

        // Failed items get lower priority
        if (item.RetryCount > 2)
        {
            item.Priority = DownloadPriority.Low;
        }

        // User-initiated items get higher priority
        if (item.Source == DownloadSource.Manual)
        {
            item.Priority = DownloadPriority.High;
        }
    }

    await _repository.UpdateBatchAsync(items);
}
```

## Concurrency Control

### Semaphore-Based Limiting

```csharp
public class ConcurrencyController
{
    private readonly SemaphoreSlim _downloadSemaphore;
    private readonly int _maxConcurrent;
    private readonly Dictionary<int, CancellationTokenSource> _activeDownloads;

    public ConcurrencyController(int maxConcurrent)
    {
        _maxConcurrent = Math.Max(1, Math.Min(maxConcurrent, 10));
        _downloadSemaphore = new SemaphoreSlim(_maxConcurrent, _maxConcurrent);
        _activeDownloads = new Dictionary<int, CancellationTokenSource>();
    }

    public async Task<bool> TryStartDownloadAsync(QueueItem item)
    {
        if (_activeDownloads.Count >= _maxConcurrent)
            return false;

        await _downloadSemaphore.WaitAsync();

        try
        {
            var cts = new CancellationTokenSource();
            _activeDownloads[item.Id] = cts;

            _ = Task.Run(async () =>
            {
                try
                {
                    await DownloadItemAsync(item, cts.Token);
                }
                finally
                {
                    _activeDownloads.Remove(item.Id);
                    _downloadSemaphore.Release();
                    await TryStartNextDownloadAsync();
                }
            });

            return true;
        }
        catch
        {
            _downloadSemaphore.Release();
            return false;
        }
    }
}
```

### Adaptive Concurrency

```csharp
public class AdaptiveConcurrencyManager
{
    private int _currentMax = 3;
    private readonly PerformanceMonitor _monitor;

    public async Task AdjustConcurrencyAsync()
    {
        var metrics = await _monitor.GetMetricsAsync();

        // Increase if system has resources
        if (metrics.CpuUsage < 50 && metrics.NetworkUtilization < 70)
        {
            _currentMax = Math.Min(_currentMax + 1, 10);
        }
        // Decrease if system is stressed
        else if (metrics.CpuUsage > 80 || metrics.NetworkUtilization > 90)
        {
            _currentMax = Math.Max(_currentMax - 1, 1);
        }

        await UpdateConcurrencyLimitAsync(_currentMax);
    }
}
```

## Queue Persistence

### Database Schema

```sql
CREATE TABLE QueueItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Url TEXT NOT NULL,
    Title TEXT,
    Priority INTEGER DEFAULT 1,
    Position INTEGER,
    Status INTEGER DEFAULT 0,
    ProgressPercentage REAL DEFAULT 0,
    RetryCount INTEGER DEFAULT 0,
    Error TEXT,
    OptionsJson TEXT,
    VideoId INTEGER REFERENCES Videos(Id),
    AddedAt TEXT NOT NULL,
    StartedAt TEXT,
    CompletedAt TEXT,
    UNIQUE(Url, Status) -- Prevent duplicate active items
);

CREATE INDEX idx_queue_status ON QueueItems(Status);
CREATE INDEX idx_queue_priority ON QueueItems(Priority DESC, Position);
```

### Automatic Persistence

```csharp
public class QueuePersistenceManager
{
    private readonly Timer _autoSaveTimer;
    private readonly TimeSpan _saveInterval = TimeSpan.FromSeconds(30);
    private bool _isDirty = false;

    public QueuePersistenceManager()
    {
        _autoSaveTimer = new Timer(
            async _ => await AutoSaveAsync(),
            null,
            _saveInterval,
            _saveInterval
        );
    }

    public void MarkDirty()
    {
        _isDirty = true;
    }

    private async Task AutoSaveAsync()
    {
        if (!_isDirty) return;

        await SaveQueueStateAsync();
        _isDirty = false;
    }

    public async Task SaveQueueStateAsync()
    {
        var items = _queueManager.GetAllItems();

        var state = new QueueState
        {
            Version = 1,
            SavedAt = DateTime.UtcNow,
            Items = items.Select(i => new QueueItemState
            {
                Id = i.Id,
                Url = i.Url,
                Priority = i.Priority,
                Position = i.Position,
                Status = i.Status,
                Progress = i.ProgressPercentage,
                RetryCount = i.RetryCount,
                OptionsJson = JsonSerializer.Serialize(i.Options)
            }).ToList()
        };

        await _repository.SaveQueueStateAsync(state);
    }
}
```

### Recovery on Startup

```csharp
public async Task LoadQueueStateAsync()
{
    var state = await _repository.GetQueueStateAsync();

    if (state == null) return;

    foreach (var itemState in state.Items)
    {
        // Resume interrupted downloads
        if (itemState.Status == QueueItemStatus.Downloading)
        {
            itemState.Status = QueueItemStatus.Queued;
            itemState.Progress = 0;  // Or resume from checkpoint
        }

        // Clear temporary states
        if (itemState.Status == QueueItemStatus.Retrying)
        {
            itemState.Status = QueueItemStatus.Failed;
        }

        var item = RestoreQueueItem(itemState);
        await AddToQueueInternalAsync(item, skipPersist: true);
    }

    _logger.LogInformation(
        "Restored queue with {Count} items",
        state.Items.Count
    );
}
```

## Queue Reordering

### Drag and Drop Support

```csharp
public async Task ReorderItemsAsync(int draggedItemId, int targetPosition)
{
    var items = await _repository.GetAllItemsAsync();
    var draggedItem = items.FirstOrDefault(i => i.Id == draggedItemId);

    if (draggedItem == null) return;

    var oldPosition = draggedItem.Position;

    // Shift other items
    if (targetPosition < oldPosition)
    {
        // Moving up
        foreach (var item in items.Where(i =>
            i.Position >= targetPosition &&
            i.Position < oldPosition))
        {
            item.Position++;
        }
    }
    else
    {
        // Moving down
        foreach (var item in items.Where(i =>
            i.Position > oldPosition &&
            i.Position <= targetPosition))
        {
            item.Position--;
        }
    }

    draggedItem.Position = targetPosition;
    await _repository.UpdateBatchAsync(items);

    OnQueueReordered();
}
```

### Move Operations

```csharp
public async Task MoveToTopAsync(int itemId)
{
    var item = await _repository.GetByIdAsync(itemId);
    if (item == null) return;

    // Get minimum position for this priority
    var minPosition = await _repository.GetMinPositionAsync(item.Priority);
    item.Position = minPosition - 1;

    await _repository.UpdateAsync(item);
}

public async Task MoveUpAsync(int itemId, int steps = 1)
{
    var items = await _repository.GetItemsSortedAsync();
    var currentIndex = items.FindIndex(i => i.Id == itemId);

    if (currentIndex <= 0) return;

    var newIndex = Math.Max(0, currentIndex - steps);
    await SwapPositionsAsync(items[currentIndex], items[newIndex]);
}
```

## Queue Statistics

### Real-Time Statistics

```csharp
public class QueueStatistics
{
    public int TotalItems { get; set; }
    public int QueuedItems { get; set; }
    public int DownloadingItems { get; set; }
    public int CompletedItems { get; set; }
    public int FailedItems { get; set; }

    public long TotalBytesDownloaded { get; set; }
    public long TotalBytesRemaining { get; set; }
    public double AverageSpeed { get; set; }
    public TimeSpan EstimatedTimeRemaining { get; set; }

    public Dictionary<DownloadPriority, int> ItemsByPriority { get; set; }
    public double SuccessRate { get; set; }
    public int RetryCount { get; set; }
}

public QueueStatistics GetStatistics()
{
    var items = _queue.ToList();

    return new QueueStatistics
    {
        TotalItems = items.Count,
        QueuedItems = items.Count(i => i.Status == QueueItemStatus.Queued),
        DownloadingItems = items.Count(i => i.Status == QueueItemStatus.Downloading),
        CompletedItems = items.Count(i => i.Status == QueueItemStatus.Completed),
        FailedItems = items.Count(i => i.Status == QueueItemStatus.Failed),

        TotalBytesDownloaded = items
            .Where(i => i.Video != null)
            .Sum(i => i.Video.FileSizeBytes ?? 0),

        ItemsByPriority = items
            .GroupBy(i => i.Priority)
            .ToDictionary(g => g.Key, g => g.Count()),

        SuccessRate = items.Count == 0 ? 100 :
            (double)items.Count(i => i.Status == QueueItemStatus.Completed) / items.Count * 100,

        RetryCount = items.Sum(i => i.RetryCount)
    };
}
```

## Queue Events

### Event System

```csharp
public class QueueChangedEventArgs : EventArgs
{
    public QueueAction Action { get; set; }
    public QueueItem? Item { get; set; }
    public IEnumerable<QueueItem>? Items { get; set; }
}

public enum QueueAction
{
    ItemAdded,
    ItemRemoved,
    ItemUpdated,
    BatchAdded,
    QueueCleared,
    PriorityChanged,
    PositionChanged,
    StatusChanged
}

// Usage
_queueManager.QueueChanged += (sender, e) =>
{
    switch (e.Action)
    {
        case QueueAction.ItemAdded:
            ShowNotification($"Added: {e.Item.Title}");
            break;
        case QueueAction.StatusChanged:
            UpdateUIStatus(e.Item);
            break;
    }
};
```

## Performance Optimization

### Memory Management

```csharp
public class QueueMemoryManager
{
    private readonly int _maxInMemoryItems = 1000;
    private readonly LRUCache<int, QueueItem> _cache;

    public async Task<QueueItem?> GetItemAsync(int id)
    {
        // Check cache first
        if (_cache.TryGet(id, out var cached))
            return cached;

        // Load from database
        var item = await _repository.GetByIdAsync(id);
        if (item != null)
        {
            _cache.Add(id, item);
        }

        return item;
    }

    public async Task TrimMemoryAsync()
    {
        // Keep only active items in memory
        var activeIds = _activeDownloads.Keys.ToHashSet();
        _cache.Trim(item => activeIds.Contains(item.Id));
    }
}
```

### Batch Processing

```csharp
public async Task ProcessQueueBatchAsync()
{
    const int batchSize = 10;
    var availableSlots = _maxConcurrent - _activeDownloads.Count;

    if (availableSlots <= 0) return;

    var itemsToStart = await _repository
        .GetQueuedItemsAsync()
        .Take(Math.Min(batchSize, availableSlots))
        .ToListAsync();

    var tasks = itemsToStart.Select(item => StartDownloadAsync(item));
    await Task.WhenAll(tasks);
}
```

## Testing

### Unit Tests

```csharp
[Fact]
public async Task AddToQueue_ValidItem_AddsSuccessfully()
{
    // Arrange
    var manager = CreateQueueManager();
    var item = CreateTestDownloadItem();

    // Act
    var result = await manager.AddToQueueAsync(item);

    // Assert
    Assert.NotNull(result);
    Assert.Equal(QueueItemStatus.Queued, result.Status);
    Assert.True(result.Id > 0);
}

[Fact]
public async Task PriorityScheduling_RespectsOrder()
{
    // Arrange
    var manager = CreateQueueManager();
    await manager.AddToQueueAsync(CreateItem(DownloadPriority.Low));
    await manager.AddToQueueAsync(CreateItem(DownloadPriority.High));
    await manager.AddToQueueAsync(CreateItem(DownloadPriority.Normal));

    // Act
    var next = await manager.GetNextItemToDownloadAsync();

    // Assert
    Assert.Equal(DownloadPriority.High, next.Priority);
}
```

## Future Enhancements

### Planned Features

1. **Smart Queue**: AI-based priority adjustment
2. **Queue Templates**: Save and load queue configurations
3. **Queue Sharing**: Export/import queues
4. **Scheduled Queue**: Time-based activation
5. **Queue Analytics**: Detailed performance metrics

### Advanced Queue Management

```csharp
// Future: Predictive queue management
public class PredictiveQueueManager
{
    public async Task OptimizeQueueAsync()
    {
        var predictions = await _mlService.PredictDownloadTimesAsync(_queue);

        // Reorder based on predicted completion times
        var optimized = predictions
            .OrderBy(p => p.UserUrgency)
            .ThenBy(p => p.PredictedDuration)
            .ToList();

        await ReorderQueueAsync(optimized);
    }
}
```

---

*Last updated: October 2024 | Version 0.2.0-beta*