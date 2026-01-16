# Plan: Fix Check & Download Integration

## Problem Summary

The "check for new videos and auto-download" workflow is **broken**:
- Background polling service exists but isn't started
- Auto-download service exists but is never called after checking
- Download rules exist but aren't evaluated on new videos
- Scheduler service exists but isn't integrated

## Current State vs Expected State

| Feature | Current | Expected |
|---------|---------|----------|
| Background polling | Not started | Runs automatically on app start |
| Check subscriptions | Manual button only | Auto + Manual |
| Auto-download | Service exists, never called | Queues videos when `AutoDownload=true` |
| Download rules | Service exists, never called | Filters/triggers based on rules |
| Scheduled downloads | Service exists, not started | Runs scheduled tasks |

---

## Phase 1: Wire Up Background Services (Priority: HIGH)

### 1.1 Start BackgroundPollingService on App Startup

**File:** `src/MakeItOffline/App.axaml.cs`

```csharp
// After building the service provider, start background services
var pollingService = services.GetRequiredService<BackgroundPollingService>();
pollingService.Start();

// Also handle app shutdown to stop gracefully
```

### 1.2 Register Missing Services in DI Container

**File:** `src/MakeItOffline/App.axaml.cs`

Add registrations:
```csharp
services.AddSingleton<IAutoDownloadService, AutoDownloadService>();
services.AddSingleton<IDownloadRuleService, DownloadRuleService>();
services.AddSingleton<ISchedulerService, SchedulerService>();
```

### 1.3 Start Scheduler Service

```csharp
var schedulerService = services.GetRequiredService<ISchedulerService>();
schedulerService.Start();
```

---

## Phase 2: Integrate Auto-Download After Subscription Check (Priority: HIGH)

### 2.1 Modify BackgroundPollingService

**File:** `src/MakeItOffline/Services/BackgroundPollingService.cs`

After checking for new videos, call auto-download:

```csharp
public async Task CheckAllSubscriptionsAsync()
{
    // Existing: Check for new videos
    var newVideos = await _subscriptionService.CheckAllSubscriptionsForNewVideosAsync();

    // NEW: Trigger auto-download for channels/playlists with AutoDownload=true
    await _autoDownloadService.CheckAndQueueNewVideosAsync();
}
```

### 2.2 Add AutoDownloadService Dependency

Inject `IAutoDownloadService` into `BackgroundPollingService` constructor.

---

## Phase 3: Integrate Download Rules (Priority: MEDIUM)

### 3.1 Evaluate Rules on New Video Detection

**File:** `src/MakeItOffline/Services/SubscriptionService.cs`

In `CheckChannelForNewVideosAsync()` and `CheckPlaylistForNewVideosAsync()`:

```csharp
// After detecting a new video
var matchingRules = await _downloadRuleService.EvaluateRulesForVideoAsync(newVideo);
if (matchingRules.Any())
{
    // Apply rule actions (custom folder, priority, tags)
    await ApplyRuleActionsAsync(newVideo, matchingRules);
}
```

### 3.2 Create Event-Based Architecture (Optional Enhancement)

Create `NewVideoDetectedEvent` that services can subscribe to:
- SubscriptionService publishes event
- AutoDownloadService subscribes
- DownloadRuleService subscribes

---

## Phase 4: Fix ViewModel DI Patterns (Priority: MEDIUM)

### 4.1 SubscriptionsViewModel

**Current Problem:** Creates its own service instances instead of using DI.

**Fix:** Use constructor injection:
```csharp
public SubscriptionsViewModel(
    ISubscriptionService subscriptionService,
    BackgroundPollingService pollingService)
{
    _subscriptionService = subscriptionService;
    _pollingService = pollingService;
}
```

### 4.2 Update ViewLocator/DataTemplates

Ensure ViewModels are resolved from DI container, not created directly.

---

## Phase 5: Add Missing UI Features (Priority: LOW)

### 5.1 Settings for Background Polling

Add to Settings view:
- Enable/disable automatic polling
- Polling interval (minutes)
- Auto-start on app launch

### 5.2 Download Rules Management UI

Create new view:
- List existing rules
- Add/edit/delete rules
- Rule conditions builder
- Rule actions configuration

### 5.3 Status Indicators

Add to UI:
- Last checked timestamp per channel
- Next scheduled check time
- Active rules count
- Auto-download enabled indicator

---

## Implementation Order

1. **Phase 1.2** - Register services in DI (5 min)
2. **Phase 1.1** - Start polling service on app start (10 min)
3. **Phase 2.1-2.2** - Wire auto-download to polling (30 min)
4. **Phase 1.3** - Start scheduler service (5 min)
5. **Phase 3.1** - Integrate rules evaluation (1 hour)
6. **Phase 4** - Fix ViewModel DI (1 hour)
7. **Phase 5** - UI enhancements (2-3 hours)

---

## Quick Win: Minimal Fix

To get the core workflow working immediately:

1. In `App.axaml.cs`, after service registration:
```csharp
// Start background services
var pollingService = provider.GetService<BackgroundPollingService>();
pollingService?.Start();
```

2. In `BackgroundPollingService.CheckAllSubscriptionsAsync()`:
```csharp
// After checking subscriptions, queue auto-downloads
// For now, simple approach - iterate channels with AutoDownload=true
var channels = await _subscriptionService.GetAllChannelSubscriptionsAsync();
foreach (var channel in channels.Where(c => c.AutoDownload))
{
    var videos = await _videoRepository.GetByChannelIdAsync(channel.Id);
    foreach (var video in videos.Where(v => v.Status == DownloadStatus.Queued))
    {
        await _queueManager.AddToQueueAsync(video.Url, DownloadPriority.Normal);
    }
}
```

---

## Files to Modify

| File | Changes |
|------|---------|
| `App.axaml.cs` | Register services, start background services |
| `BackgroundPollingService.cs` | Add auto-download integration |
| `SubscriptionService.cs` | Add rules evaluation |
| `SubscriptionsViewModel.cs` | Fix DI pattern |
| `MainWindowViewModel.cs` | Fix DI pattern |

---

## Testing Checklist

- [ ] App starts and background polling begins
- [ ] Manual "Check All" button still works
- [ ] New videos from subscribed channels are detected
- [ ] Videos from channels with AutoDownload=true are queued automatically
- [ ] Download queue processes queued items
- [ ] Completed downloads appear in Library
- [ ] Scheduled downloads run at configured times
