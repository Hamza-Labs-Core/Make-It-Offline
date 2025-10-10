## 🎯 Objective

Implement comprehensive UI testing infrastructure for Make-It-Offline using Avalonia's headless testing platform, integrated with the existing CI/CD pipeline to ensure UI quality, prevent regressions, and enable confident refactoring.

---

## 📚 Research Summary

### Testing Approaches for Avalonia Applications

After extensive research, the following options were identified:

#### 1. **Avalonia Headless Testing** ⭐ **RECOMMENDED**
- **What**: Run Avalonia apps without visible GUI for automated testing
- **Pros**:
  - ✅ Fast execution (90% of Avalonia's own tests use this)
  - ✅ Runs in CI/CD without GUI (servers, GitHub Actions)
  - ✅ Tests can run in parallel
  - ✅ Platform-agnostic (Windows/Linux/macOS)
  - ✅ Built-in Skia rendering for snapshot testing
  - ✅ Officially supported by Avalonia team
- **Cons**:
  - ❌ Can't visually see UI during tests
  - ❌ Requires learning headless-specific APIs
- **Frameworks**: XUnit or NUnit with `Avalonia.Headless.XUnit` / `Avalonia.Headless.NUnit`

#### 2. **Appium**
- **What**: Cross-platform automation framework
- **Status**: ⚠️ **NOT RECOMMENDED**
  - Unstable on desktop platforms
  - WinAppDriver abandoned by Microsoft (stuck on Appium 1)
  - Community looking for alternatives
- **Verdict**: Avoid for this project

#### 3. **FlaUI**
- **What**: .NET UI automation library for Windows apps
- **Pros**:
  - ✅ Live UI testing (can see tests running)
  - ✅ Supports Win32, WinForms, WPF, Store Apps
  - ✅ Based on Microsoft's native UI Automation libraries
- **Cons**:
  - ❌ Windows-only (no cross-platform support)
  - ❌ Not Avalonia-specific
- **Verdict**: Consider for Windows E2E smoke tests only

#### 4. **Playwright**
- **What**: Modern web browser automation framework
- **Status**: ❌ Limited desktop app support
  - Primarily for web applications
  - Only supports Electron and WebView2 apps
  - Not suitable for Avalonia
- **Verdict**: Not applicable to this project

---

## 🏗️ Proposed Implementation Plan

### Phase 1: Setup and Infrastructure (Week 1)

#### 1.1 Create UI Test Project
```bash
dotnet new xunit -n MakeItOffline.UI.Tests -o tests/MakeItOffline.UI.Tests
dotnet sln add tests/MakeItOffline.UI.Tests/MakeItOffline.UI.Tests.csproj
```

**Install required packages:**
```xml
<PackageReference Include="Avalonia.Headless.XUnit" Version="11.3.6" />
<PackageReference Include="Avalonia.Themes.Fluent" Version="11.3.6" />
<PackageReference Include="xunit" Version="2.9.0" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
<PackageReference Include="FluentAssertions" Version="7.0.0" />
```

#### 1.2 Setup Test Application
Create `tests/MakeItOffline.UI.Tests/TestApp.axaml`:
```xaml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="MakeItOffline.UI.Tests.TestApp">
  <Application.Styles>
    <FluentTheme />
  </Application.Styles>
</Application>
```

Create `tests/MakeItOffline.UI.Tests/TestApp.axaml.cs`:
```csharp
using Avalonia;
using Avalonia.Markup.Xaml;

namespace MakeItOffline.UI.Tests;

public class TestApp : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
```

#### 1.3 Configure Test Application Builder
Create `tests/MakeItOffline.UI.Tests/TestAppBuilder.cs`:
```csharp
using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(MakeItOffline.UI.Tests.TestAppBuilder))]

namespace MakeItOffline.UI.Tests;

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions
            {
                UseHeadlessDrawing = true // Enable rendering for snapshot tests
            });
}
```

---

### Phase 2: Basic UI Component Tests (Week 2)

#### 2.1 Test Structure Categories

**Unit Tests (Component-level):**
- Individual control behavior
- ViewModel bindings
- Command execution
- Property change notifications

**Integration Tests (Window-level):**
- Dialog workflows
- Window navigation
- Multi-control interactions
- Settings persistence

**Snapshot Tests (Visual regression):**
- MainWindow layout
- Settings dialog appearance
- Download item rendering
- Different UI states (empty, loading, error)

#### 2.2 Example Test Implementation

**Basic Control Test:**
```csharp
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace MakeItOffline.UI.Tests.Controls;

public class DownloadItemTests
{
    [AvaloniaFact]
    public void Should_Display_Progress_Percentage()
    {
        // Arrange
        var item = new DownloadItem
        {
            Progress = 45.5,
            Status = DownloadStatus.Downloading
        };
        var control = new DownloadItemControl { DataContext = item };

        var window = new Window { Content = control };
        window.Show();

        // Act
        var progressText = control.FindControl<TextBlock>("ProgressText");

        // Assert
        Assert.Contains("45.5%", progressText.Text);
    }

    [AvaloniaFact]
    public void Should_Execute_Cancel_Command_When_Button_Clicked()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var item = new DownloadItem { Status = DownloadStatus.Downloading };
        viewModel.DownloadItems.Add(item);

        var window = new MainWindow { DataContext = viewModel };
        window.Show();

        // Act
        var cancelButton = window.FindControl<Button>("CancelButton");
        cancelButton.RaiseClick();

        // Assert
        Assert.Equal(DownloadStatus.Cancelled, item.Status);
    }
}
```

**Snapshot Test Example:**
```csharp
[AvaloniaFact]
public async Task MainWindow_Should_Match_Snapshot()
{
    // Arrange
    var window = new MainWindow
    {
        DataContext = new MainWindowViewModel()
    };
    window.Show();

    // Act
    await Task.Delay(100); // Allow rendering
    var snapshot = window.CaptureRenderedFrame();

    // Assert
    await Verify(snapshot)
        .UseDirectory("__snapshots__")
        .UseFileName("MainWindow");
}
```

---

### Phase 3: Integration with CI/CD (Week 3)

#### 3.1 Update GitHub Actions Workflow
Add UI tests to `.github/workflows/dotnet.yml`:
```yaml
name: .NET CI with UI Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest

    steps:
    - uses: actions/checkout@v4

    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: 9.0.x

    - name: Restore dependencies
      run: dotnet restore

    - name: Build
      run: dotnet build --no-restore

    - name: Run Unit Tests
      run: dotnet test tests/MakeItOffline.Tests/MakeItOffline.Tests.csproj

    - name: Run UI Tests (Headless)
      run: dotnet test tests/MakeItOffline.UI.Tests/MakeItOffline.UI.Tests.csproj
      env:
        DISPLAY: :99 # X virtual framebuffer for Linux

    - name: Upload Test Results
      if: always()
      uses: actions/upload-artifact@v4
      with:
        name: test-results
        path: '**/TestResults/*.trx'

    - name: Upload Snapshot Failures
      if: failure()
      uses: actions/upload-artifact@v4
      with:
        name: snapshot-failures
        path: '**/__snapshots__/*.received.*'
```

#### 3.2 Configure Test Coverage
Add to test project:
```xml
<PropertyGroup>
  <CollectCoverage>true</CollectCoverage>
  <CoverletOutputFormat>cobertura</CoverletOutputFormat>
  <ExcludeByFile>**/Migrations/**</ExcludeByFile>
</PropertyGroup>
```

---

### Phase 4: Advanced Testing Scenarios (Week 4)

#### 4.1 User Interaction Simulation

**Keyboard Input:**
```csharp
[AvaloniaFact]
public void Should_Add_Download_When_URL_Entered_And_Enter_Pressed()
{
    var window = new MainWindow { DataContext = new MainWindowViewModel() };
    window.Show();

    var urlTextBox = window.FindControl<TextBox>("UrlInput");
    urlTextBox.Focus();

    window.KeyTextInput("https://example.com/video");
    window.KeyPress(Key.Enter, RawInputModifiers.None);

    Assert.NotEmpty(((MainWindowViewModel)window.DataContext).DownloadItems);
}
```

**Mouse Interactions:**
```csharp
[AvaloniaFact]
public void Should_Select_Download_Item_On_Click()
{
    var window = new MainWindow { DataContext = new MainWindowViewModel() };
    window.Show();

    var listBox = window.FindControl<ListBox>("DownloadList");
    var firstItem = listBox.ItemContainerGenerator.ContainerFromIndex(0);

    firstItem.RaiseEvent(new PointerPressedEventArgs(...));

    Assert.NotNull(viewModel.SelectedDownloadItem);
}
```

#### 4.2 Async Operation Testing
```csharp
[AvaloniaFact]
public async Task Should_Update_Progress_During_Download()
{
    var mockDownloadService = new Mock<IDownloadService>();
    var viewModel = new MainWindowViewModel(mockDownloadService.Object);

    var progressUpdates = new List<double>();
    viewModel.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(DownloadItem.Progress))
            progressUpdates.Add(viewModel.SelectedDownloadItem.Progress);
    };

    await viewModel.AddDownloadCommand.ExecuteAsync("https://example.com/video");

    Assert.True(progressUpdates.Count > 0);
    Assert.Equal(100, progressUpdates.Last());
}
```

#### 4.3 Database Integration Tests
```csharp
[AvaloniaFact]
public async Task Should_Persist_Downloaded_Video_To_Database()
{
    using var context = new MakeItOfflineDbContext();
    await context.Database.EnsureCreatedAsync();

    var repository = new VideoRepository(context);
    var downloadService = new DownloadService(settings, repository);
    var viewModel = new MainWindowViewModel(downloadService);

    var window = new MainWindow { DataContext = viewModel };
    window.Show();

    // Simulate download
    await viewModel.AddDownloadCommand.ExecuteAsync("https://example.com/video");

    // Verify database
    var videos = await repository.GetAllAsync();
    Assert.Single(videos);
}
```

---

### Phase 5: Snapshot Testing & Visual Regression (Week 5)

#### 5.1 Setup Verify Library
```bash
dotnet add package Verify.Xunit --version 26.6.0
dotnet add package Verify.ImageSharp --version 5.4.1
```

#### 5.2 Create Snapshot Baseline Tests
```csharp
[UsesVerify]
public class VisualRegressionTests
{
    [AvaloniaFact]
    public async Task MainWindow_EmptyState_Should_Match_Baseline()
    {
        var window = new MainWindow
        {
            Width = 1200,
            Height = 800,
            DataContext = new MainWindowViewModel()
        };
        window.Show();

        await Task.Delay(500); // Allow complete rendering
        var bitmap = window.CaptureRenderedFrame();

        await Verify(bitmap)
            .UseDirectory("__snapshots__")
            .UseMethodName("MainWindow_EmptyState");
    }

    [AvaloniaFact]
    public async Task SettingsDialog_Should_Match_Baseline()
    {
        var dialog = new SettingsWindow
        {
            DataContext = new AppSettings()
        };
        dialog.Show();

        await Task.Delay(300);
        var bitmap = dialog.CaptureRenderedFrame();

        await Verify(bitmap);
    }

    [AvaloniaTheory]
    [InlineData(DownloadStatus.Queued)]
    [InlineData(DownloadStatus.Downloading)]
    [InlineData(DownloadStatus.Complete)]
    [InlineData(DownloadStatus.Failed)]
    public async Task DownloadItem_Should_Render_Correctly_For_Status(
        DownloadStatus status)
    {
        var item = new DownloadItem { Status = status, Progress = 50 };
        var control = new DownloadItemControl { DataContext = item };

        var window = new Window { Content = control, Width = 600, Height = 100 };
        window.Show();

        await Task.Delay(100);
        var bitmap = window.CaptureRenderedFrame();

        await Verify(bitmap)
            .UseParameters(status);
    }
}
```

---

### Phase 6: Performance & Load Testing (Week 6)

#### 6.1 Large Dataset Tests
```csharp
[AvaloniaFact]
public async Task Should_Handle_1000_Download_Items_Without_UI_Freeze()
{
    var viewModel = new MainWindowViewModel();
    var window = new MainWindow { DataContext = viewModel };
    window.Show();

    var stopwatch = Stopwatch.StartNew();

    // Add 1000 items
    for (int i = 0; i < 1000; i++)
    {
        viewModel.DownloadItems.Add(new DownloadItem
        {
            Title = $"Video {i}",
            Url = $"https://example.com/video{i}"
        });
    }

    stopwatch.Stop();

    // UI should remain responsive
    Assert.True(stopwatch.ElapsedMilliseconds < 5000,
        "Adding 1000 items took too long");

    // Verify virtualization is working
    var listBox = window.FindControl<ListBox>("DownloadList");
    var realizedContainers = listBox.ItemContainerGenerator.Containers.Count();
    Assert.True(realizedContainers < 100,
        "Too many containers realized - virtualization not working");
}
```

#### 6.2 Memory Leak Tests
```csharp
[AvaloniaFact]
public async Task Should_Not_Leak_Memory_When_Adding_And_Removing_Items()
{
    var viewModel = new MainWindowViewModel();
    var window = new MainWindow { DataContext = viewModel };
    window.Show();

    var initialMemory = GC.GetTotalMemory(true);

    // Add and remove items 100 times
    for (int i = 0; i < 100; i++)
    {
        for (int j = 0; j < 100; j++)
            viewModel.DownloadItems.Add(new DownloadItem());

        viewModel.DownloadItems.Clear();
    }

    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();

    var finalMemory = GC.GetTotalMemory(true);
    var memoryIncrease = finalMemory - initialMemory;

    Assert.True(memoryIncrease < 10 * 1024 * 1024,
        $"Memory increased by {memoryIncrease / 1024 / 1024}MB - possible leak");
}
```

---

## 📋 Test Coverage Goals

### Minimum Coverage Targets
- **Overall**: 80%+ code coverage
- **ViewModels**: 90%+ (business logic)
- **Services**: 85%+ (critical paths)
- **UI Controls**: 70%+ (interaction testing)
- **Views**: 60%+ (integration testing)

### Critical Test Scenarios

#### Must Test (P0):
- ✅ Add download URL → Creates DownloadItem
- ✅ Download progress updates → UI reflects changes
- ✅ Download completion → Saved to database
- ✅ Download failure → Error displayed
- ✅ Settings save/load → Persists to JSON
- ✅ Settings changes → DownloadService reconfigured

#### Should Test (P1):
- ⚠️ Concurrent downloads (max limit respected)
- ⚠️ Cancel download → Status updated
- ⚠️ Retry failed download → Re-queued
- ⚠️ Remove download → Item removed
- ⚠️ Empty state → Appropriate message shown
- ⚠️ Large video list (1000+) → Virtualization works

#### Nice to Test (P2):
- 💡 Keyboard shortcuts
- 💡 Window resize behavior
- 💡 Theme switching (if implemented)
- 💡 Accessibility features
- 💡 Multi-monitor scenarios

---

## 🔧 Test Automation Best Practices

### 1. Test Organization
```
tests/
├── MakeItOffline.UI.Tests/
│   ├── Controls/          # Component unit tests
│   ├── ViewModels/        # ViewModel tests
│   ├── Windows/           # Window integration tests
│   ├── Snapshots/         # Visual regression tests
│   ├── Performance/       # Load and performance tests
│   ├── Helpers/           # Test utilities
│   └── __snapshots__/     # Baseline images
```

### 2. Test Naming Convention
```csharp
[AvaloniaFact]
public void Should_<ExpectedBehavior>_When_<Condition>()
{
    // Arrange
    // Act
    // Assert
}
```

### 3. AAA Pattern (Arrange-Act-Assert)
Always structure tests clearly:
```csharp
// Arrange - Setup test data and dependencies
var viewModel = new MainWindowViewModel();
var window = new MainWindow { DataContext = viewModel };

// Act - Execute the behavior being tested
window.Show();
viewModel.AddDownloadCommand.Execute("https://example.com");

// Assert - Verify expected outcomes
Assert.Single(viewModel.DownloadItems);
```

### 4. Test Data Management
Use builders for complex objects:
```csharp
public class DownloadItemBuilder
{
    private DownloadItem _item = new();

    public DownloadItemBuilder WithUrl(string url)
    {
        _item.Url = url;
        return this;
    }

    public DownloadItemBuilder WithStatus(DownloadStatus status)
    {
        _item.Status = status;
        return this;
    }

    public DownloadItem Build() => _item;
}

// Usage
var item = new DownloadItemBuilder()
    .WithUrl("https://example.com")
    .WithStatus(DownloadStatus.Complete)
    .Build();
```

### 5. Mocking Dependencies
```csharp
var mockDownloadService = new Mock<IDownloadService>();
mockDownloadService
    .Setup(s => s.DownloadVideoAsync(It.IsAny<DownloadItem>()))
    .ReturnsAsync(true);

var viewModel = new MainWindowViewModel(mockDownloadService.Object);
```

### 6. Parallel Test Execution
Configure in `xunit.runner.json`:
```json
{
  "parallelizeAssembly": true,
  "parallelizeTestCollections": true,
  "maxParallelThreads": 4
}
```

### 7. CI/CD Integration
- ✅ Run tests on every PR
- ✅ Block merge if tests fail
- ✅ Upload test results as artifacts
- ✅ Track coverage trends over time
- ✅ Notify on snapshot changes

---

## 📊 Success Metrics

### Quantitative
- **Test Count**: 100+ UI tests within 6 weeks
- **Coverage**: 80%+ overall, 90%+ ViewModels
- **Execution Time**: <2 minutes for full UI test suite
- **CI Build Time**: <5 minutes total (build + all tests)
- **Flakiness**: <1% test flakiness rate

### Qualitative
- ✅ Developers confident to refactor UI code
- ✅ Regressions caught before reaching users
- ✅ Visual changes reviewable via snapshots
- ✅ New features include UI tests from day 1
- ✅ Test failures provide clear error messages

---

## 🚀 Implementation Checklist

### Week 1: Setup
- [ ] Create `MakeItOffline.UI.Tests` project
- [ ] Install Avalonia.Headless.XUnit package
- [ ] Setup TestApp and TestAppBuilder
- [ ] Configure CI/CD workflow for UI tests
- [ ] Write first "hello world" UI test
- [ ] Verify tests run in GitHub Actions

### Week 2: Component Tests
- [ ] Test DownloadItem control rendering
- [ ] Test MainWindow basic interactions
- [ ] Test SettingsWindow form validation
- [ ] Test command execution (Add, Cancel, Remove)
- [ ] Test data binding (ViewModel ↔ View)
- [ ] Achieve 60% UI coverage

### Week 3: Integration Tests
- [ ] Test download workflow end-to-end
- [ ] Test settings persistence
- [ ] Test database integration
- [ ] Test error handling scenarios
- [ ] Test keyboard navigation
- [ ] Achieve 70% UI coverage

### Week 4: Advanced Scenarios
- [ ] Test async operations (downloads)
- [ ] Test concurrent download limits
- [ ] Test progress updates
- [ ] Test cancellation tokens
- [ ] Add mock service tests
- [ ] Achieve 75% UI coverage

### Week 5: Visual Regression
- [ ] Setup Verify.Xunit for snapshots
- [ ] Capture baseline snapshots
- [ ] Test all DownloadStatus states
- [ ] Test window layouts (empty, loading, error)
- [ ] Test responsive behavior
- [ ] Document snapshot review process

### Week 6: Performance & Polish
- [ ] Test 1000+ item virtualization
- [ ] Test memory leak scenarios
- [ ] Optimize slow tests
- [ ] Add test documentation
- [ ] Create PR review checklist
- [ ] Achieve 80%+ UI coverage target

---

## 📖 Resources

### Official Documentation
- [Avalonia Headless Testing](https://docs.avaloniaui.net/docs/concepts/headless/)
- [Avalonia Headless XUnit](https://docs.avaloniaui.net/docs/concepts/headless/headless-xunit)
- [Avalonia Samples - Testing](https://github.com/AvaloniaUI/Avalonia.Samples/tree/main/Testing)

### Community Resources
- [How to Automate UI testing in AvaloniaUI App](https://dev.to/ingvarx/how-to-automate-ui-testing-in-avaloniaui-app-4an4)
- [Avalonia UI Testing Discussion](https://github.com/AvaloniaUI/Avalonia/discussions/12645)

### Testing Best Practices
- [Test Automation Best Practices 2024](https://saucelabs.com/resources/blog/test-automation-best-practices-2024)
- [CI/CD Test Automation Guide](https://testgrid.io/blog/ci-cd-test-automation/)

---

## 🏷️ Labels
`enhancement` `testing` `ui` `automation` `Phase 1` `high-priority`

## 👥 Assignees
@meywd (research & planning phase)

## 📅 Timeline
**Target Start**: After PR #10 and #11 merge
**Estimated Duration**: 6 weeks
**Dependencies**: CI/CD pipeline (#9), Unit Tests (#8)

---

**Note**: This is a comprehensive plan that balances thoroughness with pragmatism. We can adjust timelines and priorities based on project needs and resource availability.
