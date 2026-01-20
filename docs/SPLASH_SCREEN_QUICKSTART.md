# Splash Screen Quick Start Guide

## Quick Implementation (5 Minutes)

### Step 1: Files Already Created

All necessary files have been created:

```
✅ SplashWindow.axaml
✅ SplashWindow.axaml.cs
✅ SplashViewModel.cs
✅ WelcomeWindow.axaml
✅ WelcomeWindow.axaml.cs
✅ WelcomeViewModel.cs
✅ InitializationService.cs
✅ App.axaml.cs.SPLASH_INTEGRATED
```

### Step 2: Enable Splash Screen

Replace current `App.axaml.cs`:

```bash
# Backup current file
cp src/MakeItOffline/App.axaml.cs src/MakeItOffline/App.axaml.cs.backup

# Use new implementation
cp src/MakeItOffline/App.axaml.cs.SPLASH_INTEGRATED src/MakeItOffline/App.axaml.cs
```

Or manually:
1. Open `App.axaml.cs.SPLASH_INTEGRATED`
2. Copy its contents
3. Replace contents of `App.axaml.cs`

### Step 3: Build and Run

```bash
dotnet build
dotnet run --project src/MakeItOffline/MakeItOffline.Avalonia.csproj
```

That's it! The splash screen will now appear on startup.

## What You Get

### Splash Screen Features
- ✅ Modern dark theme with glass effect
- ✅ Loading progress with status messages
- ✅ Smooth fade-in/fade-out animations
- ✅ Real-time initialization feedback
- ✅ Error handling and logging

### Welcome Screen Features (First Run)
- ✅ Feature showcase with cards
- ✅ Optional setup wizard
- ✅ Tartube import detection
- ✅ "Don't show again" preference
- ✅ Clean, modern design

## Customization

### Change Logo/Icon

Edit `SplashWindow.axaml` line 73-82:

```xml
<!-- Replace with your own icon/logo -->
<Border Width="120" Height="120" Background="#FF0078D4">
    <!-- Put your logo here -->
</Border>
```

### Add Custom Initialization Step

Edit `InitializationService.cs` in `GetInitializationTasks()`:

```csharp
new InitializationTask
{
    StatusMessage = "Your custom step...",
    Action = async () => await YourMethodAsync(),
    IsCritical = false
}
```

### Change Progress Messages

Messages are defined in `InitializationService.GetInitializationTasks()`:

```csharp
StatusMessage = "Your custom message here..."
```

## Testing

### Test First-Run Experience

Delete settings to trigger welcome screen:

**Windows:**
```powershell
del %APPDATA%\MakeItOffline\settings.json
```

**macOS/Linux:**
```bash
rm ~/.config/MakeItOffline/settings.json
```

### Test Tartube Import Detection

Create a fake Tartube database:

**Windows:**
```powershell
mkdir %APPDATA%\tartube
echo "" > %APPDATA%\tartube\tartube.db
```

**macOS/Linux:**
```bash
mkdir -p ~/.config/tartube
touch ~/.config/tartube/tartube.db
```

## Troubleshooting

### Splash doesn't show

**Issue:** Window not appearing

**Fix:** Check that `SplashWindow.Show()` is being called:
```csharp
_splashWindow.Show(); // Line 38 in App.axaml.cs
```

### Build errors

**Issue:** Missing references

**Fix:** Build the project to ensure all files are included:
```bash
dotnet restore
dotnet build
```

### Progress bar doesn't update

**Issue:** ViewModel not connected

**Fix:** Verify DataContext is set:
```csharp
_splashWindow = new SplashWindow(_splashViewModel);
```

## Performance Metrics

Expected performance:
- **Splash visible:** < 100ms from launch
- **Full init:** < 2 seconds
- **Transition:** 300ms smooth fade

## Next Steps

1. **Customize the logo** - Add your app icon to splash screen
2. **Add initialization tasks** - Include any startup requirements
3. **Configure welcome screen** - Customize feature cards and messaging
4. **Test on all platforms** - Verify on Windows/macOS/Linux

## Rollback

To revert to previous behavior:

```bash
# Restore backup
cp src/MakeItOffline/App.axaml.cs.backup src/MakeItOffline/App.axaml.cs

# Or manually remove splash screen code
# and restore original OnFrameworkInitializationCompleted
```

## Support

For detailed implementation details, see:
- `docs/SPLASH_SCREEN_IMPLEMENTATION.md` - Full documentation
- `src/MakeItOffline/Services/InitializationService.cs` - Initialization logic
- `src/MakeItOffline/Views/SplashWindow.axaml` - Splash UI design

## License

Part of Make-It-Offline project.
