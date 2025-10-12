# MakeItOffline.UI.Tests

This directory contains UI tests for the Make-It-Offline application using Avalonia's headless testing platform.

## Overview

UI tests use **Avalonia.Headless.XUnit** to test Avalonia UI components without requiring a visible GUI. This allows tests to run in CI/CD environments and enables parallel test execution.

## Test Structure

- **Views/** - Tests for Avalonia Views and Windows
  - `MainWindowTests.cs` - Tests for main application window (11 tests)
  - `SettingsWindowTests.cs` - Tests for settings window (5 tests)

- **Helpers/** - Helper classes for UI testing
  - `AvaloniaTestBase.cs` - Base class with common UI testing utilities
  - `SnapshotExtensions.cs` - Extension methods for capturing UI snapshots

**Total UI Tests: 21** ✅ All passing

## Running Tests

```bash
# Run all UI tests
dotnet test tests/MakeItOffline.UI.Tests

# Run UI tests with coverage
dotnet test tests/MakeItOffline.UI.Tests --collect:"XPlat Code Coverage"

# Run specific test class
dotnet test tests/MakeItOffline.UI.Tests --filter "FullyQualifiedName~MainWindowTests"

# Run in verbose mode
dotnet test tests/MakeItOffline.UI.Tests --verbosity detailed
```

## Test Philosophy

UI tests follow these principles:
- **Headless Execution**: All tests run without visible GUI using Avalonia's headless platform
- **Fast**: Tests execute quickly and can run in parallel
- **Isolation**: Each test is independent and doesn't affect others
- **AAA Pattern**: Arrange, Act, Assert structure
- **Descriptive Names**: Test names clearly describe what is being tested
- **Thread Safety**: All UI interactions happen on the UI thread using `RunOnUIThread` helpers

## Dependencies

- **Avalonia.Headless.XUnit**: Headless testing support for Avalonia UI
- **xUnit**: Test framework with `[AvaloniaFact]` attribute support
- **FluentAssertions**: Readable assertion syntax
- **Verify.Xunit**: Snapshot testing framework for regression testing
- **Verify.ImageSharp**: Image comparison support for visual regression testing
- **coverlet.collector**: Code coverage tool

## Key Features

### Headless Testing

Tests use the `[AvaloniaFact]` attribute instead of `[Fact]` to run within an Avalonia headless application context:

```csharp
[AvaloniaFact]
public void MainWindow_ShouldInitializeSuccessfully()
{
    var window = RunOnUIThread(() => new MainWindow());
    window.Should().NotBeNull();
}
```

### UI Thread Helpers

The `AvaloniaTestBase` class provides helpers to safely execute code on the UI thread:

```csharp
// Synchronous execution
var result = RunOnUIThread(() => new MainWindow());

// Wait for UI thread to become idle
WaitForIdle();
```

### Test Categories

1. **Initialization Tests**: Verify windows and views initialize correctly
2. **Layout Tests**: Verify window sizes and properties
3. **Binding Tests**: Verify DataContext and data binding work correctly
4. **Command Tests**: Verify UI commands execute properly
5. **Rendering Tests**: Verify windows render without exceptions

## Benefits of Headless Testing

✅ **Fast**: 90% of Avalonia's own tests use headless testing  
✅ **Portable**: Runs on Windows, Linux, and macOS without GUI  
✅ **CI/CD Ready**: Runs in GitHub Actions and other CI systems  
✅ **Parallel**: Tests can run concurrently for faster execution  
✅ **Reliable**: No GUI timing issues or platform-specific quirks  

## Coverage

UI tests cover:
- Window initialization and properties
- Layout and sizing
- ViewModel binding
- Command execution
- Dialog state management
- Navigation between views
- Rendering without exceptions

## Future Enhancements

Potential additions for comprehensive UI testing:

### Visual Regression Testing

Visual regression testing is now **available** using Verify.Xunit:

```csharp
using Avalonia.Headless.XUnit;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

// Snapshot testing using Verify.Xunit and Avalonia's rendering
[AvaloniaFact]
public async Task MainWindow_VisualSnapshot_ShouldMatchBaseline()
{
    // Arrange
    var window = RunOnUIThread(() => new MainWindow());
    RunOnUIThread(() => window.Show());
    WaitForIdle();

    // Act
    var snapshot = await window.CaptureSnapshotAsync();

    // Assert - First run creates baseline, subsequent runs compare
    await Verify(snapshot);
}
```

The infrastructure is configured with:
- **TestAppBuilder.cs**: Configures Avalonia headless app with Skia rendering for snapshots
- **ModuleInitializer.cs**: Configures Verify.Xunit with ImageSharp support
- **SnapshotExtensions.cs**: Extension method `CaptureSnapshotAsync()` for capturing window snapshots
- Snapshots stored in `__snapshots__/` directory for version control

**Note**: On the first test run, Verify will create `.received.txt` files. Review them and accept by renaming to `.verified.txt` to establish the baseline.

### Interaction Testing
```csharp
// Test user interactions like clicks and input
[AvaloniaFact]
public void AddDownloadButton_Click_ShouldOpenDialog()
{
    var window = CreateWindow();
    var button = window.FindControl<Button>("AddDownloadButton");
    button.RaiseClick();
    window.IsDialogOpen.Should().BeTrue();
}
```

### Performance Testing
```csharp
// Test UI responsiveness with large data sets
[AvaloniaFact]
public void DownloadList_With1000Items_ShouldRenderQuickly()
{
    var window = CreateWindowWith1000Items();
    var renderTime = MeasureRenderTime(window);
    renderTime.Should().BeLessThan(TimeSpan.FromMilliseconds(100));
}
```

## Notes

- All tests run in headless mode - no visible windows appear during test execution
- Tests automatically run on the Avalonia UI thread via `[AvaloniaFact]`
- Use `RunOnUIThread` helper for any operations that need to run on UI thread
- Use `WaitForIdle` to ensure bindings and layout passes complete before assertions
- UI tests complement the existing unit tests in `MakeItOffline.Tests`

## References

- [Avalonia Headless Testing Documentation](https://docs.avaloniaui.net/docs/guides/implementation-guides/testing)
- [Avalonia.Headless.XUnit GitHub](https://github.com/AvaloniaUI/Avalonia)
