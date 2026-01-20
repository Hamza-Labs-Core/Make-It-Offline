# Splash Screen Integration Checklist

## Pre-Integration

### Requirements Verification

- [ ] **Avalonia 11.3.7+** installed
  ```bash
  dotnet list package | grep Avalonia
  ```

- [ ] **CommunityToolkit.Mvvm 8.2.1+** installed
  ```bash
  dotnet list package | grep CommunityToolkit.Mvvm
  ```

- [ ] **Serilog** configured and working
  ```bash
  dotnet list package | grep Serilog
  ```

- [ ] **.NET 9.0** as target framework
  ```bash
  cat src/MakeItOffline/MakeItOffline.Avalonia.csproj | grep TargetFramework
  ```

### Backup Current Files

- [ ] Backup existing `App.axaml.cs`
  ```bash
  cp src/MakeItOffline/App.axaml.cs src/MakeItOffline/App.axaml.cs.backup
  ```

- [ ] Commit current working state to git
  ```bash
  git add -A
  git commit -m "Backup before splash screen integration"
  ```

## Integration Steps

### 1. Verify File Creation

All files should already exist. Verify with:

```bash
# Check Views
ls -la src/MakeItOffline/Views/SplashWindow.axaml
ls -la src/MakeItOffline/Views/SplashWindow.axaml.cs
ls -la src/MakeItOffline/Views/WelcomeWindow.axaml
ls -la src/MakeItOffline/Views/WelcomeWindow.axaml.cs

# Check ViewModels
ls -la src/MakeItOffline/ViewModels/SplashViewModel.cs
ls -la src/MakeItOffline/ViewModels/WelcomeViewModel.cs

# Check Services
ls -la src/MakeItOffline/Services/InitializationService.cs

# Check Integration File
ls -la src/MakeItOffline/App.axaml.cs.SPLASH_INTEGRATED
```

**Checklist:**
- [ ] SplashWindow.axaml exists
- [ ] SplashWindow.axaml.cs exists
- [ ] WelcomeWindow.axaml exists
- [ ] WelcomeWindow.axaml.cs exists
- [ ] SplashViewModel.cs exists
- [ ] WelcomeViewModel.cs exists
- [ ] InitializationService.cs exists
- [ ] App.axaml.cs.SPLASH_INTEGRATED exists

### 2. Enable Splash Screen

Replace the application entry point:

```bash
cp src/MakeItOffline/App.axaml.cs.SPLASH_INTEGRATED src/MakeItOffline/App.axaml.cs
```

**Checklist:**
- [ ] App.axaml.cs replaced with integrated version
- [ ] No syntax errors in replaced file

### 3. Build Project

```bash
dotnet restore
dotnet build
```

**Checklist:**
- [ ] No build errors
- [ ] No build warnings (review any warnings)
- [ ] All dependencies restored

### 4. Initial Test Run

```bash
dotnet run --project src/MakeItOffline/MakeItOffline.Avalonia.csproj
```

**Checklist:**
- [ ] Splash window appears
- [ ] No exceptions in console
- [ ] Progress bar updates
- [ ] Status messages change
- [ ] Application transitions to main window
- [ ] No errors in logs

## Testing Scenarios

### Scenario 1: Normal Startup

**Steps:**
1. Launch application normally
2. Observe splash screen
3. Watch progress bar
4. Verify transition to main window

**Expected Results:**
- [ ] Splash visible within 100ms
- [ ] Progress updates smoothly
- [ ] All 9 initialization steps execute
- [ ] Smooth fade transition
- [ ] Main window appears
- [ ] No errors logged

### Scenario 2: First Run Experience

**Setup:**
```bash
# Delete settings to simulate first run
rm %APPDATA%\MakeItOffline\settings.json  # Windows
rm ~/.config/MakeItOffline/settings.json   # macOS/Linux
```

**Steps:**
1. Launch application
2. Wait for welcome window
3. Review welcome content
4. Click "Get Started"

**Expected Results:**
- [ ] Welcome window appears after splash
- [ ] Feature cards display correctly
- [ ] Setup wizard option available
- [ ] Buttons work correctly
- [ ] Transitions to main window

### Scenario 3: Tartube Migration

**Setup:**
```bash
# Create fake Tartube database
mkdir %APPDATA%\tartube  # Windows
mkdir ~/.config/tartube  # macOS/Linux

# Create empty database file
echo "" > %APPDATA%\tartube\tartube.db  # Windows
touch ~/.config/tartube/tartube.db       # macOS/Linux
```

**Steps:**
1. Launch application
2. Check welcome window
3. Verify Tartube import option appears

**Expected Results:**
- [ ] Migration card is visible
- [ ] Import checkbox is enabled
- [ ] Option can be toggled

### Scenario 4: Error Handling

**Test Critical Error:**
1. Make database directory read-only
2. Launch application
3. Observe error handling

**Expected Results:**
- [ ] Error dialog appears
- [ ] Error details shown
- [ ] Error logged to file
- [ ] Application exits gracefully

**Test Non-Critical Error:**
1. Disconnect from internet (for update check)
2. Launch application
3. Verify application continues

**Expected Results:**
- [ ] Warning logged
- [ ] Initialization continues
- [ ] Application starts normally

### Scenario 5: Performance Testing

**Measure Startup Time:**
1. Close application completely
2. Launch and measure time to main window
3. Check logs for timing information

**Expected Results:**
- [ ] Splash visible < 100ms
- [ ] Total initialization < 2 seconds
- [ ] Smooth animations (no stuttering)
- [ ] Memory usage < 200MB idle

## Visual Verification

### Splash Screen

- [ ] **Layout**
  - [ ] Centered on screen
  - [ ] Frameless window
  - [ ] Rounded corners (16px)
  - [ ] Glass effect visible

- [ ] **Logo**
  - [ ] 120×120px size
  - [ ] Blue background (#0078D4)
  - [ ] Drop shadow visible
  - [ ] Icon centered

- [ ] **Text**
  - [ ] App name: 32px, bold, white
  - [ ] Tagline: 14px, gray
  - [ ] Version: 12px, muted
  - [ ] All text readable

- [ ] **Progress**
  - [ ] Progress bar 6px height
  - [ ] Blue color (#0078D4)
  - [ ] Pulse animation visible
  - [ ] Status updates correctly

- [ ] **Animations**
  - [ ] Fade-in smooth
  - [ ] Progress pulse smooth
  - [ ] Fade-out smooth
  - [ ] No flickering

### Welcome Screen

- [ ] **Layout**
  - [ ] Centered on screen
  - [ ] 700×550px size
  - [ ] Header distinct from content
  - [ ] Footer fixed at bottom

- [ ] **Header**
  - [ ] Title: 28px, bold
  - [ ] Subtitle: 14px
  - [ ] Dark background (#252525)
  - [ ] Border at bottom

- [ ] **Feature Cards**
  - [ ] 2-column grid
  - [ ] Consistent spacing
  - [ ] Hover effect works
  - [ ] Icons visible
  - [ ] Text readable

- [ ] **Setup Card**
  - [ ] Blue background (#0A3A5C)
  - [ ] Border matches theme
  - [ ] Checkbox works
  - [ ] Icon visible

- [ ] **Migration Card** (if Tartube detected)
  - [ ] Yellow-ish background
  - [ ] Checkbox works
  - [ ] Only visible when applicable

- [ ] **Footer**
  - [ ] "Don't show" checkbox works
  - [ ] Skip button clickable
  - [ ] Get Started button prominent
  - [ ] Layout horizontal

## Log Verification

### Check Application Logs

**Location:**
- Windows: `%APPDATA%\MakeItOffline\logs\`
- macOS/Linux: `~/.config/MakeItOffline/logs/`

**What to Look For:**

- [ ] Application start logged
  ```
  [INF] Application initialized successfully
  ```

- [ ] Initialization steps logged
  ```
  [INF] Starting application initialization (9 steps)
  [INF] Initialization step 1/9: Checking directories...
  [INF] Initialization step 2/9: Loading settings...
  ...
  [INF] Application initialization completed successfully
  ```

- [ ] No unexpected errors
  ```
  # Should NOT see:
  [ERR] Failed initialization step: ...
  [ERR] Fatal error during initialization...
  ```

- [ ] Service startup logged
  ```
  [INF] BackgroundPollingService started successfully
  [INF] SchedulerService started successfully
  ```

## Platform-Specific Testing

### Windows

- [ ] Glass effect renders correctly
- [ ] Drop shadows visible
- [ ] Frameless window works
- [ ] Taskbar icon appears correctly
- [ ] DPI scaling works (125%, 150%, 200%)

### macOS

- [ ] Vibrancy effects work
- [ ] Retina display renders correctly
- [ ] Window chrome appropriate
- [ ] App icon in dock
- [ ] Light/dark mode respected

### Linux

- [ ] Transparency works (if compositor available)
- [ ] Fallback to solid background graceful
- [ ] Window manager compatibility
- [ ] HiDPI scaling works
- [ ] GTK/Qt theme integration

## Performance Benchmarks

### Startup Performance

Measure with logging:

```csharp
// Check logs for timing
[INF] Application initialized successfully. Main window created with DI.
// Time from app start to this log should be < 2 seconds
```

**Targets:**
- [ ] Splash display: < 100ms
- [ ] DI configuration: < 200ms
- [ ] Database init: < 500ms
- [ ] Full initialization: < 2000ms
- [ ] Transition: 300ms

### Memory Usage

Use Task Manager / Activity Monitor:

- [ ] Splash window: ~5MB
- [ ] Welcome window: ~8MB
- [ ] After transition: < 200MB idle
- [ ] No memory leaks on close

## Troubleshooting Checklist

### Splash Doesn't Appear

**Check:**
- [ ] `_splashWindow.Show()` is called
- [ ] Window is on UI thread
- [ ] No exceptions in startup code
- [ ] Avalonia version compatible

**Fix:**
```csharp
// Ensure on UI thread
await Dispatcher.UIThread.InvokeAsync(() => {
    _splashWindow.Show();
});
```

### Build Errors

**Check:**
- [ ] All files included in project
- [ ] Namespaces correct
- [ ] Dependencies restored
- [ ] No circular references

**Fix:**
```bash
dotnet clean
dotnet restore
dotnet build
```

### Progress Doesn't Update

**Check:**
- [ ] ViewModel bound to view
- [ ] `INotifyPropertyChanged` working
- [ ] Progress methods called correctly
- [ ] UI thread updates

**Fix:**
```csharp
// Verify DataContext
_splashWindow = new SplashWindow(_splashViewModel);
```

### Welcome Shows Every Time

**Check:**
- [ ] Settings file being saved
- [ ] First-run detection logic
- [ ] File permissions
- [ ] Settings path correct

**Fix:**
```csharp
// Verify save is called
await _settingsService.SaveSettingsAsync(settings);
```

### Initialization Hangs

**Check:**
- [ ] No deadlocks (sync-over-async)
- [ ] All tasks have timeouts
- [ ] Database accessible
- [ ] No infinite loops

**Fix:**
```csharp
// Use ConfigureAwait
await dbService.InitializeAsync().ConfigureAwait(false);
```

## Post-Integration

### Code Review

- [ ] Review all new code for quality
- [ ] Check for code smells
- [ ] Verify error handling
- [ ] Ensure logging is comprehensive
- [ ] No hardcoded values
- [ ] Comments where necessary

### Documentation Update

- [ ] Update CHANGELOG.md
- [ ] Update README.md (if applicable)
- [ ] Document any configuration changes
- [ ] Update user guide (if exists)

### Git Commit

```bash
git add src/MakeItOffline/Views/SplashWindow.*
git add src/MakeItOffline/Views/WelcomeWindow.*
git add src/MakeItOffline/ViewModels/SplashViewModel.cs
git add src/MakeItOffline/ViewModels/WelcomeViewModel.cs
git add src/MakeItOffline/Services/InitializationService.cs
git add src/MakeItOffline/App.axaml.cs
git add docs/SPLASH_SCREEN_*.md

git commit -m "Add splash screen and welcome window

- Implement modern splash screen with progress tracking
- Add first-run welcome experience
- Create InitializationService for async startup
- Add Tartube migration detection
- Include comprehensive documentation

Features:
- 9-step initialization with progress reporting
- Smooth fade transitions
- Glass effect and modern UI
- Error handling for failed initialization
- Platform-specific optimizations"
```

### Final Verification

- [ ] Full application test
- [ ] All features working
- [ ] No regressions introduced
- [ ] Performance acceptable
- [ ] Logs clean
- [ ] Ready for release

## Rollback Plan

If issues occur, revert with:

```bash
# Restore backup
cp src/MakeItOffline/App.axaml.cs.backup src/MakeItOffline/App.axaml.cs

# Or use git
git checkout HEAD -- src/MakeItOffline/App.axaml.cs

# Rebuild
dotnet build
```

## Success Criteria

All items should be checked before considering integration complete:

- [ ] All files created and in correct locations
- [ ] App.axaml.cs successfully replaced
- [ ] Project builds without errors
- [ ] Application runs without exceptions
- [ ] Splash screen displays correctly
- [ ] Welcome screen works on first run
- [ ] All animations smooth
- [ ] Performance targets met
- [ ] All tests pass
- [ ] Documentation complete
- [ ] Code committed to git

## Next Steps

After successful integration:

1. [ ] Test on multiple platforms (Windows, macOS, Linux)
2. [ ] Get user feedback on first-run experience
3. [ ] Monitor logs for any issues
4. [ ] Consider adding telemetry (with user opt-in)
5. [ ] Plan for future enhancements (animated logo, etc.)

## Support

If you encounter issues:

1. Check logs in `%APPDATA%\MakeItOffline\logs\` (Windows) or `~/.config/MakeItOffline/logs\` (macOS/Linux)
2. Review documentation in `docs/SPLASH_SCREEN_IMPLEMENTATION.md`
3. Create GitHub issue with:
   - Error message
   - Stack trace
   - Log excerpt
   - Platform information

## Completion

Integration is complete when:

✅ All checklist items marked
✅ All tests passing
✅ No errors in logs
✅ Performance acceptable
✅ Code reviewed and committed

**Congratulations! Splash screen successfully integrated.**
