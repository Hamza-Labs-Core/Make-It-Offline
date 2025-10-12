# Visual Regression Testing

This directory contains snapshot-based visual regression tests for the Make-It-Offline UI using [Verify.Xunit](https://github.com/VerifyTests/Verify) and [Verify.ImageSharp](https://github.com/VerifyTests/Verify.ImageSharp).

## Overview

Visual regression testing ensures that UI changes are intentional by capturing screenshots of the application and comparing them against verified baseline images. Any pixel differences between the current render and the baseline trigger a test failure, requiring explicit review and approval.

## Architecture

### Technology Stack
- **Verify.Xunit** (26.6.0): Snapshot testing framework
- **Verify.ImageSharp** (4.4.1): Image comparison support
- **Avalonia Headless Testing**: Render UI without display

### Key Components

1. **VisualRegressionTestBase** (`Helpers/VisualRegressionTestBase.cs`)
   - Base class for all snapshot tests
   - Provides reusable snapshot capture utilities
   - Methods:
     - `CaptureWindowSnapshotAsync()`: Capture full window screenshots
     - `CaptureControlSnapshotAsync()`: Capture individual control screenshots
     - `CreateWindowWithViewModelAsync<TWindow, TViewModel>()`: Create windows with ViewModels for testing
   - Standard window sizes: `StandardWindowSize` (1280x720), `CompactWindowSize` (800x600), `LargeWindowSize` (1920x1080)

2. **Snapshot Tests** (`Snapshots/*SnapshotTests.cs`)
   - MainWindowSnapshotTests: Tests for main application window (8 tests)
   - SettingsWindowSnapshotTests: Tests for settings window (6 tests)

3. **Verified Baselines** (`__snapshots__/`)
   - `.verified.png`: Approved baseline images
   - `.verified.txt`: Metadata about image dimensions
   - These files are committed to git

## Writing Snapshot Tests

### Basic Pattern

```csharp
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Snapshots;

public class MyWindowSnapshotTests : VisualRegressionTestBase
{
    private static async Task VerifyBitmapAsync(Bitmap? bitmap, string fileName)
    {
        using var stream = new MemoryStream();
        bitmap!.Save(stream);
        stream.Position = 0;

        await Verify(stream, "png")
            .UseFileName(fileName);
    }

    [AvaloniaFact]
    public async Task MyWindow_DefaultState_ShouldMatchBaseline()
    {
        // Arrange - Create window with specific state
        var viewModel = new MyViewModel();
        var window = await CreateWindowWithViewModelAsync<MyWindow, MyViewModel>(() => viewModel);

        WaitForIdle();

        // Act - Capture snapshot
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert - Compare against verified baseline
        await VerifyBitmapAsync(snapshot, "MyWindow_DefaultState");
    }
}
```

### Best Practices

1. **Use Fixed Data**: Always use fixed dates, values, and data to ensure deterministic rendering
   ```csharp
   AddedDate = new DateTime(2024, 1, 15)  // Good
   AddedDate = DateTime.UtcNow            // Bad - non-deterministic
   ```

2. **Clear Sample Data**: Always clear any default sample data before adding test data
   ```csharp
   viewModel.Items.Clear();  // Clear defaults first
   viewModel.Items.Add(/* test data */);
   ```

3. **Name Tests Descriptively**: Use pattern `ComponentName_StateDescription_ShouldMatchBaseline`
   ```csharp
   MainWindow_EmptyState_ShouldMatchBaseline()
   MainWindow_WithDownloads_ShouldMatchBaseline()
   MainWindow_DownloadStatus_Queued_ShouldMatchBaseline()
   ```

4. **Test All States**: Create tests for each distinct UI state
   - Empty states
   - Populated states
   - Different statuses (Queued, Downloading, Complete, Failed, Cancelled)
   - Dialog open states
   - Different configuration variations

5. **Wait for Rendering**: Always call `WaitForIdle()` after setup to ensure layout completes
   ```csharp
   var window = await CreateWindowWithViewModelAsync<MyWindow, MyViewModel>(() => viewModel);
   WaitForIdle();  // Important!
   var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);
   ```

## Running Snapshot Tests

### First Run (Creating Baselines)

When you first create a snapshot test, it will fail and generate `.received.png` and `.received.txt` files:

```bash
# Run the new tests
dotnet test --filter "FullyQualifiedName~MyWindowSnapshotTests"

# Tests will fail - this is expected!
# Check the generated snapshots in __snapshots__/
```

### Accepting Baselines

After visually reviewing the `.received.png` files and confirming they look correct:

```bash
cd tests/MakeItOffline.UI.Tests/__snapshots__/

# Accept PNG baselines
for f in MyWindow*.received.png; do
    cp "$f" "${f%.received.png}.verified.png"
done

# Accept TXT metadata
for f in MyWindow*.received.txt; do
    cp "$f" "${f%.received.txt}.verified.txt"
done

# Commit the verified baselines
git add __snapshots__/
git commit -m "Add MyWindow snapshot baselines"
```

### Subsequent Runs

After baselines are established, tests will pass as long as the UI matches:

```bash
dotnet test --filter "FullyQualifiedName~SnapshotTests"
```

## Handling Test Failures

When a snapshot test fails, it means the current UI rendering doesn't match the verified baseline.

### Workflow

1. **Test fails**: Verify generates `.received.png` showing current state
2. **Review changes**: Compare `.received.png` to `.verified.png`
3. **Decide action**:
   - **Intentional change**: Accept new baseline (see below)
   - **Unintentional regression**: Fix the UI bug

### Accepting Updated Baselines

If the UI change is intentional (e.g., you redesigned a component):

```bash
cd tests/MakeItOffline.UI.Tests/__snapshots__/

# Accept all changes
for f in *.received.png; do
    cp "$f" "${f%.received.png}.verified.png"
done

for f in *.received.txt; do
    cp "$f" "${f%.received.txt}.verified.txt"
done

# Or accept specific test
cp MyWindow_DefaultState.received.png MyWindow_DefaultState.verified.png
cp MyWindow_DefaultState.received.txt MyWindow_DefaultState.verified.txt

git add __snapshots__/
git commit -m "Update visual regression baselines for redesign"
```

### Visual Diff Tools

Verify can generate `.diff.png` files showing pixel differences. To view:

1. Install a diff viewer: [DiffPlex](https://github.com/VerifyTests/Verify.DiffPlex)
2. Or use an image diff tool like ImageMagick:
   ```bash
   compare verified.png received.png diff.png
   ```

## CI/CD Integration

### GitHub Actions

The PR workflow (`.github/workflows/pr.yml`) includes:

1. **Run all tests** including snapshots
2. **Upload failures** as artifacts if snapshots don't match
3. **Comment on PR** with instructions for reviewing failures

When a snapshot test fails in CI:

1. Download the `snapshot-failures` artifact from the workflow run
2. Review `.received.png` files locally
3. If intentional, accept baselines and push
4. If unintentional, fix the UI and push again

### Preventing Accidental Commits

The `.gitignore` should exclude received files:

```
# Verify test output
*.received.*
*.diff.*
```

Only `.verified.*` files should be committed.

## Existing Tests

### MainWindowSnapshotTests (8 tests)

1. **MainWindow_EmptyState**: No downloads in list
2. **MainWindow_WithDownloads**: 3 downloads in different states (Downloading 45%, Complete, Queued)
3. **MainWindow_DownloadStatus_Queued**: Single queued download
4. **MainWindow_DownloadStatus_Downloading**: Active download with progress (33%, 1.5 MB/s)
5. **MainWindow_DownloadStatus_Complete**: Completed download
6. **MainWindow_DownloadStatus_Failed**: Failed download with error message
7. **MainWindow_DownloadStatus_Cancelled**: Cancelled download
8. **MainWindow_AddDownloadDialogOpen**: Add download dialog visible

### SettingsWindowSnapshotTests (6 tests)

1. **SettingsWindow_DefaultState**: Default settings configuration
2. **SettingsWindow_CustomDownloadPath**: Custom download folder path
3. **SettingsWindow_DifferentQuality**: Quality set to 720p with subtitles enabled
4. **SettingsWindow_MaxConcurrentDownloads**: Max concurrent downloads set to 10
5. **SettingsWindow_AllSettingsCustomized**: All settings with custom values
6. **SettingsWindow_MinimalConcurrentDownloads**: Minimal settings (1 concurrent, 360p)

## Troubleshooting

### Issue: Tests fail with "CaptureRenderedFrame returned null"

**Solution**: Ensure `TestAppBuilder.cs` has `UseHeadlessDrawing = false`:

```csharp
public static AppBuilder BuildAvaloniaApp()
    => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions
        {
            UseHeadlessDrawing = false  // Required for snapshots
        });
```

### Issue: Snapshots saved as text metadata instead of PNG

**Solution**: Use the `VerifyBitmapAsync()` helper pattern:

```csharp
private static async Task VerifyBitmapAsync(Bitmap? bitmap, string fileName)
{
    using var stream = new MemoryStream();
    bitmap!.Save(stream);
    stream.Position = 0;

    await Verify(stream, "png")
        .UseFileName(fileName);
}
```

### Issue: Tests fail with non-deterministic timestamps

**Solution**: Use fixed `DateTime` values in test data:

```csharp
AddedDate = new DateTime(2024, 1, 15)  // Fixed date
CompletedDate = new DateTime(2024, 1, 14)
```

### Issue: Snapshots vary between runs

**Causes**:
- Non-fixed data (random values, current timestamps)
- Animations not completed (add longer delays)
- Font rendering differences (ensure consistent environment)

**Solution**:
- Use `WaitForIdle()` to ensure rendering completes
- Use fixed test data
- Run tests in consistent environment (CI uses same OS/fonts)

## References

- [Verify.Xunit Documentation](https://github.com/VerifyTests/Verify)
- [Verify.ImageSharp Documentation](https://github.com/VerifyTests/Verify.ImageSharp)
- [Avalonia Headless Testing](https://docs.avaloniaui.net/docs/guides/building-cross-platform-applications/testing)
- [Make-It-Offline Issue #32: Visual Regression Testing](https://github.com/meywd/Make-It-Offline/issues/32)

## Future Enhancements

Potential improvements to the snapshot testing infrastructure:

1. **Component Library Tests**: Add snapshot tests for individual UI components
2. **Theme Variations**: Test both light and dark themes
3. **Responsive Layouts**: Test different window sizes (800x600, 1280x720, 1920x1080)
4. **Localization**: Test UI with different languages
5. **Accessibility**: Test high-contrast modes
6. **Performance**: Add performance benchmarks for rendering
7. **Cross-Platform**: Run snapshots on Windows, macOS, Linux (font rendering may vary)
