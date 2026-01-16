# Clipboard Monitoring Integration Guide

This guide provides step-by-step instructions for integrating the clipboard monitoring feature into Make-It-Offline.

## Overview

The clipboard monitoring feature automatically detects video URLs copied to the clipboard and provides quick actions to download or subscribe.

### Components Created

1. **Models**
   - `ClipboardMonitorSettings.cs` - Configuration settings
   - `UrlDetectionResult.cs` - Parsed URL information

2. **Services**
   - `IClipboardMonitorService.cs` - Service interface
   - `ClipboardMonitorService.cs` - Implementation

3. **ViewModels**
   - `ClipboardNotificationViewModel.cs` - Notification popup logic

4. **Views**
   - `ClipboardNotificationView.axaml` - Notification UI
   - `Settings/ClipboardMonitorSettingsPanel.axaml` - Settings UI

## Integration Steps

### Step 1: Register Services (Dependency Injection)

In your `App.axaml.cs` or service registration file, add the clipboard monitoring service:

```csharp
// Register clipboard monitor service as singleton
services.AddSingleton<IClipboardMonitorService>(provider =>
{
    var logger = provider.GetRequiredService<ILogger>();
    var settings = provider.GetRequiredService<ISettingsService>();

    return new ClipboardMonitorService(
        logger,
        settings.CurrentSettings.ClipboardMonitor
    );
});

// Register notification ViewModel as transient
services.AddTransient<ClipboardNotificationViewModel>();
```

### Step 2: Initialize in MainWindowViewModel

Add clipboard monitoring initialization to `MainWindowViewModel.cs`:

```csharp
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Models;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IClipboardMonitorService _clipboardMonitor;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private ClipboardNotificationViewModel? _clipboardNotification;

    public MainWindowViewModel(
        // ... existing dependencies
        IClipboardMonitorService clipboardMonitor,
        ClipboardNotificationViewModel clipboardNotificationViewModel)
    {
        // ... existing initialization

        _clipboardMonitor = clipboardMonitor;
        ClipboardNotification = clipboardNotificationViewModel;

        // Subscribe to URL detection events
        _clipboardMonitor.UrlDetected += OnUrlDetected;

        // Start monitoring
        _ = _clipboardMonitor.StartMonitoringAsync();
    }

    private async void OnUrlDetected(object? sender, UrlDetectionResult result)
    {
        _logger.Information("URL detected from clipboard: {Url}", result.NormalizedUrl);

        var settings = _settingsService.CurrentSettings.ClipboardMonitor;

        // Auto-add to queue if enabled
        if (settings.AutoAddToQueue)
        {
            await AutoAddToQueueAsync(result);
            return;
        }

        // Show notification popup
        await ClipboardNotification?.ShowNotificationAsync(
            result,
            settings.ShowPreviewInfo
        );

        // Auto-dismiss if configured
        if (settings.NotificationTimeoutSeconds > 0)
        {
            _ = ClipboardNotification?.AutoDismissAfterAsync(
                settings.NotificationTimeoutSeconds
            );
        }
    }

    private async Task AutoAddToQueueAsync(UrlDetectionResult result)
    {
        var downloadItem = new DownloadItem
        {
            Url = result.NormalizedUrl,
            Status = DownloadStatus.Pending,
            AddedAt = DateTime.Now
        };

        await _queueManager.AddToQueueAsync(downloadItem);

        _logger.Information("Auto-added URL to queue: {Url}", result.NormalizedUrl);
    }

    // Handle focus-based monitoring (optional)
    public async Task OnWindowActivatedAsync()
    {
        if (!_settingsService.CurrentSettings.ClipboardMonitor.ContinuousMonitoring)
        {
            // Check clipboard when window gains focus
            await _clipboardMonitor.CheckClipboardOnceAsync();
        }
    }

    public void Dispose()
    {
        _clipboardMonitor.UrlDetected -= OnUrlDetected;
        _clipboardMonitor.StopMonitoring();
    }
}
```

### Step 3: Add Notification UI to MainWindow

In `MainWindow.axaml`, add the notification view:

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:views="using:MakeItOffline.Avalonia.Views"
        x:Class="MakeItOffline.Avalonia.Views.MainWindow">

    <Grid>
        <!-- Existing main content -->
        <ContentControl Content="{Binding CurrentView}" />

        <!-- Clipboard Notification Overlay (appears on top) -->
        <Panel HorizontalAlignment="Right"
               VerticalAlignment="Bottom"
               Margin="20">
            <views:ClipboardNotificationView
                DataContext="{Binding ClipboardNotification}" />
        </Panel>
    </Grid>
</Window>
```

### Step 4: Wire Up Window Focus Events (for focus-based monitoring)

In `MainWindow.axaml.cs`:

```csharp
protected override void OnActivated(EventArgs e)
{
    base.OnActivated(e);

    // Check clipboard when window gains focus
    if (DataContext is MainWindowViewModel vm)
    {
        _ = vm.OnWindowActivatedAsync();
    }
}
```

### Step 5: Add Settings Panel to Settings Window

In `SettingsWindow.axaml` or `SettingsView.axaml`:

```xml
<TabControl>
    <!-- Existing tabs -->
    <TabItem Header="General">...</TabItem>
    <TabItem Header="Downloads">...</TabItem>

    <!-- Add Clipboard Monitoring tab -->
    <TabItem Header="Clipboard Monitoring">
        <views:ClipboardMonitorSettingsPanel
            DataContext="{Binding Settings.ClipboardMonitor}" />
    </TabItem>
</TabControl>
```

### Step 6: Handle Settings Changes

Ensure settings changes are applied to the service:

```csharp
// In SettingsService or SettingsViewModel
partial void OnSettingsChanged()
{
    // Update clipboard monitor with new settings
    _clipboardMonitor.UpdateSettings(Settings.ClipboardMonitor);
}
```

## URL Pattern Support

The service currently detects these URL patterns:

### YouTube
- Videos: `youtube.com/watch?v=VIDEO_ID`, `youtu.be/VIDEO_ID`
- Shorts: `youtube.com/shorts/VIDEO_ID`
- Channels: `youtube.com/channel/CHANNEL_ID`, `youtube.com/@USERNAME`
- Playlists: `youtube.com/playlist?list=PLAYLIST_ID`
- Live Streams: `youtube.com/live/VIDEO_ID`

### Other Platforms
- Vimeo: `vimeo.com/VIDEO_ID`
- Dailymotion: `dailymotion.com/video/VIDEO_ID`

## Adding New Platform Support

To add support for additional platforms:

1. Add regex pattern to `ClipboardMonitorService.cs`:
```csharp
private static readonly Regex NewPlatformRegex = new(
    @"pattern here",
    RegexOptions.Compiled | RegexOptions.IgnoreCase);
```

2. Add parsing method:
```csharp
private UrlDetectionResult? TryParseNewPlatformUrl(string url)
{
    var match = NewPlatformRegex.Match(url);
    if (match.Success)
    {
        return new UrlDetectionResult
        {
            Url = url,
            NormalizedUrl = $"https://platform.com/video/{match.Groups[1].Value}",
            UrlType = UrlType.Video,
            VideoId = match.Groups[1].Value,
            IsValid = true,
            Platform = "PlatformName"
        };
    }
    return null;
}
```

3. Call in `ParseUrl()` method:
```csharp
public UrlDetectionResult ParseUrl(string url)
{
    // ... existing checks

    result = TryParseNewPlatformUrl(trimmedUrl);
    if (result != null) return result;

    // ...
}
```

4. Update settings panel documentation in `ClipboardMonitorSettingsPanel.axaml`

## Testing

### Manual Testing

1. **Enable clipboard monitoring** in Settings > Clipboard Monitoring
2. **Copy a YouTube URL** (e.g., `https://www.youtube.com/watch?v=dQw4w9WgXcQ`)
3. **Verify notification appears** with correct video information
4. **Test action buttons**:
   - "Add to Queue" - should add to download queue
   - "Dismiss" - should close notification
5. **Test channel URL** (e.g., `https://www.youtube.com/@channel`)
   - Verify "Subscribe" button appears
6. **Test auto-add mode**:
   - Enable "Automatically add URLs to download queue"
   - Copy URL
   - Verify it's added to queue without notification

### Unit Testing

Run the unit tests (when implemented):

```bash
dotnet test --filter ClipboardMonitorServiceTests
```

## Configuration Options

| Setting | Default | Description |
|---------|---------|-------------|
| `Enabled` | `true` | Enable/disable clipboard monitoring |
| `AutoAddToQueue` | `false` | Automatically add detected URLs without prompting |
| `ContinuousMonitoring` | `false` | Poll clipboard every N seconds vs focus-based |
| `PollingIntervalSeconds` | `2` | How often to check clipboard (continuous mode) |
| `NotificationStyle` | `"Popup"` | Notification type: Popup, Toast, or Silent |
| `NotificationTimeoutSeconds` | `10` | Auto-dismiss after N seconds (0 = no auto-dismiss) |
| `ShowPreviewInfo` | `true` | Fetch and show video title/thumbnail |
| `AutoSubscribeToChannels` | `false` | Auto-subscribe to channels instead of downloading |
| `IgnoreDuplicates` | `true` | Skip already-processed URLs |

## Troubleshooting

### Clipboard monitoring not working
- **Check settings**: Ensure "Enable clipboard monitoring" is checked
- **Check permissions**: Avalonia needs clipboard access
- **Check logs**: Look for "ClipboardMonitorService" entries

### URLs not detected
- **Verify URL format**: Check against supported patterns
- **Test with ParseUrl()**: Use debugger to test URL parsing
- **Check regex patterns**: Ensure they match the URL structure

### Notification not showing
- **Check notification style**: "Silent" mode won't show notifications
- **Check auto-add setting**: Auto-add mode skips notifications
- **Verify ViewModel binding**: Ensure ClipboardNotification is bound in MainWindow

### Performance issues
- **Reduce polling frequency**: Increase `PollingIntervalSeconds`
- **Use focus-based monitoring**: Disable `ContinuousMonitoring`
- **Disable preview info**: Set `ShowPreviewInfo = false`

## Best Practices

1. **Resource Usage**: Use focus-based monitoring instead of continuous polling for better performance
2. **User Experience**: Show preview info to help users identify videos before downloading
3. **Duplicate Prevention**: Keep `IgnoreDuplicates` enabled to avoid annoying users
4. **Auto-dismiss**: Use reasonable timeout (10-30 seconds) to avoid cluttering the UI
5. **Logging**: Monitor clipboard service logs to identify issues

## Future Enhancements

Potential improvements for future versions:

- [ ] Support for more platforms (Twitch, Twitter, etc.)
- [ ] Batch URL detection (detect multiple URLs at once)
- [ ] Custom URL patterns (user-defined regex)
- [ ] History of detected URLs
- [ ] Blacklist/whitelist for specific domains
- [ ] Smart detection (analyze page content, not just URL)
- [ ] Browser extension integration
- [ ] Mobile clipboard sync (cross-device)

## Dependencies

The clipboard monitoring feature requires:

- **Avalonia 11.3.6+** - For clipboard API access
- **Serilog** - For logging
- **CommunityToolkit.Mvvm** - For MVVM patterns
- **YoutubeDLSharp** - For fetching video metadata (optional, for preview)

## License

Same as Make-It-Offline main project.
