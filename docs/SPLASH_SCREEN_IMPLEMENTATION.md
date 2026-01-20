# Splash Screen & Welcome Screen Implementation Guide

## Overview

This document describes the splash screen and welcome screen implementation for Make-It-Offline, providing a modern first-run experience with async initialization progress tracking.

## Architecture

### Components

1. **SplashWindow** - Displays during application initialization
2. **WelcomeWindow** - First-run experience for new users
3. **InitializationService** - Coordinates async startup tasks
4. **SplashViewModel** - Manages splash screen state and progress
5. **WelcomeViewModel** - Handles welcome screen logic and user preferences

## Features

### Splash Screen

- **Modern Dark Theme**: Matches application design system
- **Progress Tracking**: Shows real-time initialization progress
- **Smooth Animations**: Fade-in/fade-out transitions
- **Glass Effect**: Modern blur and shadow effects
- **Status Messages**: Clear feedback on what's loading
- **Error Handling**: Graceful error display with detailed logging

### Welcome Screen

- **Feature Showcase**: Highlights key application features
- **First-Run Setup**: Optional setup wizard
- **Tartube Migration**: Automatic detection and import option
- **User Preferences**: Skip option and "don't show again" setting
- **Responsive Design**: Clean, card-based layout

## Implementation

### 1. Splash Screen Flow

```
App Start
  ↓
Show SplashWindow (immediate)
  ↓
Initialize DI Container (sync)
  ↓
Run InitializationService (async)
  ├── Check directories
  ├── Load settings
  ├── Initialize database
  ├── Verify yt-dlp
  ├── Check for updates
  ├── Verify FFmpeg
  ├── Load download queue
  └── Start background services
  ↓
Check if first run
  ↓
First Run? → WelcomeWindow → MainWindow
No → Fade to MainWindow
```

### 2. Initialization Tasks

The `InitializationService` executes tasks in order with progress reporting:

| Step | Task | Critical | Description |
|------|------|----------|-------------|
| 1 | Directory Check | Yes | Ensure app directories exist |
| 2 | Load Settings | Yes | Load application configuration |
| 3 | Database Init | Yes | Initialize SQLite database |
| 4 | yt-dlp Verify | No | Check yt-dlp installation |
| 5 | yt-dlp Update | No | Check for yt-dlp updates |
| 6 | FFmpeg Verify | No | Check FFmpeg installation |
| 7 | Load Queue | No | Load download queue from DB |
| 8 | Start Services | No | Start background services |

**Critical tasks** will stop initialization if they fail. Non-critical tasks are logged but don't prevent startup.

### 3. First-Run Detection

The application detects first run by checking if the download directory has been configured:

```csharp
private async Task<bool> CheckIfFirstRunAsync()
{
    var settings = settingsService.LoadSettings();
    return string.IsNullOrEmpty(settings.DownloadDirectory);
}
```

### 4. Welcome Screen Options

Users can choose:
- **Show Setup Wizard**: Configure download locations and preferences
- **Import Tartube Data**: Migrate from existing Tartube installation
- **Don't Show Again**: Skip welcome screen on next launch

## Usage

### Basic Usage (Replace Current App.axaml.cs)

To enable splash screen, replace `App.axaml.cs` with `App.axaml.cs.SPLASH_INTEGRATED`:

```bash
# Backup current file
mv src/MakeItOffline/App.axaml.cs src/MakeItOffline/App.axaml.cs.backup

# Use new implementation
mv src/MakeItOffline/App.axaml.cs.SPLASH_INTEGRATED src/MakeItOffline/App.axaml.cs
```

### Customizing Initialization Steps

Add custom initialization tasks in `InitializationService.GetInitializationTasks()`:

```csharp
new InitializationTask
{
    StatusMessage = "Loading custom data...",
    Action = async () => await LoadCustomDataAsync(),
    IsCritical = false // Set to true if startup should fail if this task fails
}
```

### Progress Reporting

The `SplashViewModel` provides methods for updating progress:

```csharp
// Update status message
_splashViewModel.UpdateStatus("Loading settings...");

// Update progress with current/max values
_splashViewModel.UpdateProgress(3, 8);

// Update progress as percentage
_splashViewModel.UpdateProgressPercentage(75);

// Set indeterminate progress (for unknown duration tasks)
_splashViewModel.SetIndeterminate(true);

// Mark as complete
_splashViewModel.SetComplete();
```

## Styling

### Splash Screen Colors

```css
- Background: #000000 (90% opacity with glass effect)
- Border: #0078D4 (brand blue)
- Logo Background: #0078D4
- Text Primary: #FFFFFF
- Text Secondary: #B0B0B0
- Text Tertiary: #606060
- Progress Bar: #0078D4
- Progress Background: #2D2D2D
```

### Welcome Screen Layout

- **Header**: 80px height, brand colors
- **Content**: Scrollable with 40px padding
- **Feature Cards**: 2-column grid with hover effects
- **Footer**: 60px height with action buttons

## Error Handling

### Initialization Failures

If a critical initialization task fails:

1. Error is logged with Serilog
2. Error dialog is shown to user
3. Application exits after 5 seconds

```csharp
catch (InitializationException ex)
{
    Log.Error(ex, "Fatal error during initialization");
    ShowErrorDialog(ex);
    await Task.Delay(5000);
    Environment.Exit(1);
}
```

### Non-Critical Failures

Non-critical tasks that fail are logged but don't stop initialization:

```csharp
catch (Exception ex)
{
    if (task.IsCritical)
        throw new InitializationException(message, ex);

    Log.Warning("Non-critical step failed: {Message}", ex.Message);
    // Continue with next task
}
```

## Testing

### Manual Testing Checklist

- [ ] Splash screen appears immediately on launch
- [ ] Progress bar updates smoothly
- [ ] Status messages change appropriately
- [ ] Smooth fade transition to main window
- [ ] Welcome screen shows on first run
- [ ] Feature cards display correctly
- [ ] Tartube migration option appears if Tartube is detected
- [ ] Setup wizard option works
- [ ] "Don't show again" persists setting
- [ ] Error handling works for failed initialization

### Simulating First Run

Delete the settings file to simulate first run:

```bash
# Windows
rm %APPDATA%\MakeItOffline\settings.json

# macOS/Linux
rm ~/.config/MakeItOffline/settings.json
```

### Testing Error Scenarios

Force initialization errors by:

1. Making database directory read-only
2. Corrupting settings.json
3. Removing write permissions from app data folder

## Performance Considerations

### Startup Time Targets

- Splash screen visible: < 100ms from launch
- Full initialization: < 2 seconds (target)
- Transition animation: 300ms

### Optimization Tips

1. **Load DI Container Synchronously**: Prevents startup deadlock
2. **Show Window First**: Display splash before async operations
3. **Parallel Tasks**: Run independent tasks concurrently
4. **Lazy Loading**: Defer non-essential initialization
5. **Background Services**: Start after main window is visible

## Future Enhancements

### Planned Features

- [ ] Animated logo (spinning/pulsing download icon)
- [ ] Network connectivity check during initialization
- [ ] Automatic yt-dlp update during splash screen
- [ ] Theme selection in welcome screen
- [ ] Tutorial/onboarding tour after welcome screen
- [ ] Custom splash screen images
- [ ] Telemetry opt-in during welcome

### Advanced Animations

Consider adding:
- Skeleton loading placeholders
- Particle effects for logo
- Progress bar gradient animation
- Staggered card animations in welcome screen

## Troubleshooting

### Splash Screen Doesn't Appear

**Cause**: Window rendering timing issue

**Solution**: Ensure `SplashWindow.Show()` is called on UI thread:
```csharp
await Dispatcher.UIThread.InvokeAsync(() => {
    _splashWindow.Show();
});
```

### Welcome Screen Shows Every Time

**Cause**: First-run detection not persisting

**Solution**: Verify settings are being saved:
```csharp
await _settingsService.SaveSettingsAsync(settings);
```

### Initialization Hangs

**Cause**: Deadlock from sync-over-async

**Solution**: Use `ConfigureAwait(false)` in initialization tasks:
```csharp
await dbService.InitializeAsync().ConfigureAwait(false);
```

## Files Created

```
src/MakeItOffline/
├── Views/
│   ├── SplashWindow.axaml              # Splash screen XAML
│   ├── SplashWindow.axaml.cs           # Splash screen code-behind
│   ├── WelcomeWindow.axaml             # Welcome screen XAML
│   └── WelcomeWindow.axaml.cs          # Welcome screen code-behind
├── ViewModels/
│   ├── SplashViewModel.cs              # Splash screen view model
│   └── WelcomeViewModel.cs             # Welcome screen view model
├── Services/
│   └── InitializationService.cs        # Async initialization coordinator
└── App.axaml.cs.SPLASH_INTEGRATED      # Updated app entry point
```

## References

- [Avalonia Window Documentation](https://docs.avaloniaui.net/docs/controls/window)
- [Avalonia Animations](https://docs.avaloniaui.net/docs/animations/transitions)
- [MVVM Toolkit](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/)
- [Serilog Logging](https://serilog.net/)

## License

Part of Make-It-Offline project. See LICENSE file for details.
