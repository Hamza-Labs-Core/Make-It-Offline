# Avalonia Appium Integration Testing Research

**Date:** 2025-10-15
**Status:** Research Complete
**Purpose:** Evaluate Appium as a testing approach for Make-It-Offline

## Executive Summary

Avalonia provides Appium-based integration testing capabilities for cross-platform UI automation. However, **the Avalonia team recommends using headless testing over Appium for most scenarios** due to stability concerns with Appium on desktop platforms. This document analyzes both approaches to inform testing strategy decisions.

### Key Findings

| Aspect | Appium Testing | Headless Testing (Recommended) |
|--------|----------------|-------------------------------|
| **Stability** | Unstable on desktop platforms | Stable and reliable |
| **Platform Support** | Windows (WinAppDriver), macOS | All Avalonia platforms |
| **Speed** | Slower (requires UI rendering) | Fast (no graphical overhead) |
| **Parallelization** | Limited | Full parallel test execution |
| **CI/CD Friendly** | Requires display server setup | Runs anywhere |
| **Visual Verification** | Can capture screenshots | Optional Skia rendering + screenshots |
| **Maintenance Status** | WinAppDriver abandoned, stuck on Appium 1 | Actively maintained |

**Recommendation:** Use **Avalonia Headless Testing** as the primary testing framework. Reserve Appium for specific scenarios requiring real platform UI automation.

---

## 1. Avalonia Appium Testing Overview

### 1.1 What is Appium Testing in Avalonia?

Appium is a cross-platform UI automation framework originally designed for mobile applications. Avalonia uses it for integration testing on Windows (via WinAppDriver) and macOS platforms. Tests drive the actual application UI through platform-specific automation APIs.

### 1.2 Current Status and Limitations

According to the [Avalonia Discussion #12645](https://github.com/AvaloniaUI/Avalonia/discussions/12645):

- **Appium is "pretty unstable on desktop"** - acknowledged by Avalonia maintainers
- **WinAppDriver has been abandoned by Microsoft** - no longer actively maintained
- **Stuck on Appium 1** - cannot easily upgrade to Appium 2
- **Platform-specific quirks** - macOS requires retries, timing issues
- **Limited to Windows and macOS** - no Linux support

### 1.3 When to Use Appium

Appium testing should be reserved for:

- Testing platform-specific native window decorations
- Verifying native context menus and tray icons
- Testing actual screen coordinates and window positioning
- Integration testing with platform automation APIs
- Scenarios requiring real OS-level UI interaction

---

## 2. Architecture and Setup

### 2.1 Required Dependencies

Based on [Avalonia.IntegrationTests.Appium.csproj](https://github.com/AvaloniaUI/Avalonia/blob/master/tests/Avalonia.IntegrationTests.Appium/Avalonia.IntegrationTests.Appium.csproj):

```xml
<ItemGroup>
  <!-- For Appium 1.x -->
  <PackageReference Include="Appium.WebDriver" Version="4.4.0"
                    Condition="'$(APPIUM1)' == 'true'" />

  <!-- For Appium 2.x -->
  <PackageReference Include="Appium.WebDriver" Version="5.0.0-rc.8"
                    Condition="'$(APPIUM2)' == 'true'" />

  <!-- Test framework -->
  <PackageReference Include="xunit" />
  <PackageReference Include="Xunit.Extensions.Ordering" Version="1.4.5" />
</ItemGroup>
```

### 2.2 Platform-Specific Requirements

**Windows:**
- Install [WinAppDriver](https://github.com/Microsoft/WinAppDriver) (deprecated but still required)
- Run WinAppDriver service on port 4723
- Build application in Debug mode

**macOS:**
- Install Appium via npm: `npm install -g appium`
- Grant Xcode Helper necessary accessibility permissions
- Run Appium server: `appium`

### 2.3 Test Application Setup

Create a fixture to initialize the Appium driver:

```csharp
public class DefaultAppFixture : IDisposable
{
    private const string TestAppPath = @"..\..\..\..\samples\IntegrationTestApp\bin\Debug\net8.0\IntegrationTestApp.exe";
    private const string TestAppBundleId = "net.avaloniaui.avalonia.integrationtestapp";

    public DefaultAppFixture()
    {
        var options = new AppiumOptions();

        if (OperatingSystem.IsWindows())
        {
            ConfigureWin32Options(options);
            Session = new WindowsDriver(
                new Uri("http://127.0.0.1:4723"),
                options);

            // Set foreground window to ensure test app is active
            SetForegroundWindow(new IntPtr(int.Parse(
                Session.WindowHandles[0].Substring(2),
                NumberStyles.AllowHexSpecifier)));
        }
        else if (OperatingSystem.IsMacOS())
        {
            ConfigureMacOptions(options);
            Session = new MacDriver(
                new Uri("http://127.0.0.1:4723/wd/hub"),
                options);
        }
        else
        {
            throw new PlatformNotSupportedException();
        }
    }

    protected virtual void ConfigureWin32Options(AppiumOptions options, string? app = null)
    {
        options.AddAdditionalCapability(MobileCapabilityType.App,
            app ?? Path.GetFullPath(TestAppPath));
        options.AddAdditionalCapability(MobileCapabilityType.PlatformName,
            MobilePlatform.Windows);
    }

    protected virtual void ConfigureMacOptions(AppiumOptions options)
    {
        options.AddAdditionalCapability(MobileCapabilityType.PlatformName,
            MobilePlatform.MacOS);
        options.AddAdditionalCapability(MobileCapabilityType.BundleId,
            TestAppBundleId);
    }

    public AppiumDriver Session { get; }

    public void Dispose()
    {
        Session?.Dispose();
    }
}
```

### 2.4 Test Base Class

Create a base class for all tests to handle navigation:

```csharp
public class TestBase
{
    protected TestBase(DefaultAppFixture fixture, string pageName)
    {
        Session = fixture.Session;

        var retry = 0;

        for (;;)
        {
            try
            {
                var pager = Session.FindElementByAccessibilityId("Pager");
                var page = pager.FindElementByName(pageName);
                page.Click();
                break;
            }
            catch (WebDriverException) when (retry++ < 3)
            {
                // MacOS sometimes needs time to recover after screen transitions
                Thread.Sleep(1000);
            }
        }
    }

    protected AppiumDriver Session { get; }
}
```

**Key observations:**
- Retry logic handles macOS timing issues
- Navigation to specific test pages
- Protected Session property for test methods

---

## 3. Element Location Strategies

### 3.1 AutomationProperties in XAML

Avalonia uses `AutomationProperties` to make UI elements discoverable by Appium:

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="IntegrationTestApp.Pages.AutomationPage">
    <StackPanel>
        <!-- Method 1: Using Name property -->
        <TextBlock Name="TextBlockWithName">
            TextBlockWithName
        </TextBlock>

        <!-- Method 2: Using AutomationProperties.AutomationId (preferred) -->
        <TextBlock Name="NotTheAutomationId"
                   AutomationProperties.AutomationId="TextBlockWithNameAndAutomationId">
            TextBlockWithNameAndAutomationId
        </TextBlock>

        <!-- Method 3: Using LabeledBy for accessibility -->
        <TextBlock Name="TextBlockAsLabel">Label for TextBox</TextBlock>
        <TextBox Name="LabeledByTextBox"
                 AutomationProperties.LabeledBy="{Binding #TextBlockAsLabel}">
            Foo
        </TextBox>

        <!-- Method 4: Semantic markup for accessibility -->
        <TextBlock Name="TextBlockWithHeader1"
                   AutomationProperties.ControlTypeOverride="Header"
                   AutomationProperties.HeadingLevel="1">
            Header 1
        </TextBlock>
    </StackPanel>
</UserControl>
```

### 3.2 Finding Elements in Tests

```csharp
[Collection("Default")]
public class AutomationTests : TestBase
{
    public AutomationTests(DefaultAppFixture fixture)
        : base(fixture, "Automation")
    {
    }

    [Fact]
    public void AutomationId()
    {
        // Find by Name property
        var byName = Session.FindElementByAccessibilityId("TextBlockWithName");

        // Find by AutomationProperties.AutomationId (takes precedence)
        var byAutomationId = Session.FindElementByAccessibilityId("TextBlockWithNameAndAutomationId");
    }

    [Fact]
    public void LabeledBy()
    {
        var label = Session.FindElementByAccessibilityId("TextBlockAsLabel");
        var labeledTextBox = Session.FindElementByAccessibilityId("LabeledByTextBox");

        Assert.Equal("Label for TextBox", label.Text);
        Assert.Equal("Label for TextBox", labeledTextBox.GetName());
    }
}
```

**Priority order for element identification:**
1. `AutomationProperties.AutomationId` (highest priority)
2. `Name` property (fallback)
3. Other properties like `Text`, `Title`, etc.

### 3.3 Advanced Element Location

```csharp
// Find by XPath
var children = element.FindElementsByXPath("*//*");

// Find by tag name
var titlebar = window.FindElementsByTagName("TitleBar").FirstOrDefault();

// Find by name (text content)
var closeButton = titlebar?.FindElementByName("Close");

// Find by accessibility ID (most reliable)
var button = Session.FindElementByAccessibilityId("BasicButton");
```

---

## 4. Interaction Patterns

### 4.1 Basic Button Tests

```csharp
[Collection("Default")]
public class ButtonTests : TestBase
{
    public ButtonTests(DefaultAppFixture fixture) : base(fixture, "Button") { }

    [Fact]
    public void DisabledButton()
    {
        var button = Session.FindElementByAccessibilityId("DisabledButton");

        Assert.Equal("Disabled Button", button.Text);
        Assert.False(button.Enabled);
    }

    [Fact]
    public void BasicButton()
    {
        var button = Session.FindElementByAccessibilityId("BasicButton");

        Assert.Equal("Basic Button", button.Text);
        Assert.True(button.Enabled);
    }

    [PlatformFact(TestPlatforms.Windows)]
    public void ButtonWithAcceleratorKey()
    {
        var button = Session.FindElementByAccessibilityId("ButtonWithAcceleratorKey");

        Assert.Equal("Ctrl+B", button.GetAttribute("AcceleratorKey"));
    }
}
```

### 4.2 Mouse Interactions

```csharp
// Click an element
button.Click();

// Get element bounds for precise clicking
var rect = element.Rect;

// Click at specific coordinates (advanced)
var actions = new Actions(Session);
actions.MoveToElement(element, rect.Width / 2, rect.Height / 2)
       .Click()
       .Perform();
```

### 4.3 Keyboard Interactions

```csharp
// Type text into a focused element
textBox.SendKeys("Hello World");

// Send special keys
textBox.SendKeys(Keys.Enter);
textBox.SendKeys(Keys.Tab);

// Keyboard shortcuts
textBox.SendKeys(Keys.Control + "a"); // Select all
```

### 4.4 Window Interactions

```csharp
// Get system chrome buttons (platform-specific)
public static WindowChrome GetSystemChromeButtons(this AppiumWebElement window)
{
    if (OperatingSystem.IsMacOS())
    {
        var closeButton = window.FindElementsByAccessibilityId("_XCUI:CloseWindow")
            .FirstOrDefault();
        var fullscreenButton = window.FindElementsByAccessibilityId("_XCUI:FullScreenWindow")
            .FirstOrDefault();
        var minimizeButton = window.FindElementsByAccessibilityId("_XCUI:MinimizeWindow")
            .FirstOrDefault();
        var zoomButton = window.FindElementsByAccessibilityId("_XCUI:ZoomWindow")
            .FirstOrDefault();
        return new(closeButton, minimizeButton, zoomButton, fullscreenButton, null);
    }

    if (OperatingSystem.IsWindows())
    {
        var titlebar = window.FindElementsByTagName("TitleBar").FirstOrDefault();
        var closeButton = titlebar?.FindElementByName("Close");
        var minimizeButton = titlebar?.FindElementByName("Minimize");
        var maximizeButton = titlebar?.FindElementByName("Maximize");
        return new(closeButton, minimizeButton, maximizeButton, null, titlebar);
    }

    throw new NotSupportedException("GetChromeButtons not supported on this platform.");
}

// Example usage in test
[Fact]
public void WindowChromeButtons()
{
    var window = Session.FindElementByAccessibilityId("MainWindow");
    var chrome = window.GetSystemChromeButtons();

    Assert.NotNull(chrome.CloseButton);
    Assert.NotNull(chrome.MinimizeButton);
    Assert.NotNull(chrome.MaximizeButton);
}
```

---

## 5. Waiting Strategies

### 5.1 Explicit Waits

```csharp
using OpenQA.Selenium.Support.UI;

// Wait for element to be visible
var wait = new WebDriverWait(Session, TimeSpan.FromSeconds(10));
var element = wait.Until(driver =>
    driver.FindElementByAccessibilityId("ElementId"));

// Wait for condition
wait.Until(driver =>
    driver.FindElementByAccessibilityId("StatusLabel").Text == "Complete");
```

### 5.2 Retry Logic for Platform Quirks

```csharp
// Retry pattern for macOS timing issues
var retry = 0;
for (;;)
{
    try
    {
        var element = Session.FindElementByAccessibilityId("ElementId");
        element.Click();
        break;
    }
    catch (WebDriverException) when (retry++ < 3)
    {
        // MacOS sometimes needs time between operations
        Thread.Sleep(1000);
    }
}
```

### 5.3 Implicit Waits (Not Recommended)

```csharp
// Avoid using implicit waits - they can cause unpredictable delays
// Session.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
```

---

## 6. Best Practices from Avalonia Team

### 6.1 Use Platform-Specific Test Attributes

```csharp
// Custom attribute for platform-specific tests
[PlatformFact(TestPlatforms.Windows)]
public void WindowsOnlyTest()
{
    // Test only runs on Windows
}

[PlatformFact(TestPlatforms.MacOS)]
public void MacOSOnlyTest()
{
    // Test only runs on macOS
}

[PlatformTheory(TestPlatforms.All)]
[InlineData(1)]
[InlineData(2)]
public void CrossPlatformTheory(int value)
{
    // Theory that runs on all platforms
}
```

Implementation:

```csharp
[Flags]
public enum TestPlatforms
{
    None = 0,
    Windows = 1,
    MacOS = 2,
    Linux = 4,
    All = Windows | MacOS | Linux
}

public class PlatformFactAttribute : FactAttribute
{
    public PlatformFactAttribute(TestPlatforms platforms)
    {
        if (!platforms.HasFlag(GetCurrentPlatform()))
        {
            Skip = $"Test not supported on {GetCurrentPlatform()}";
        }
    }

    private static TestPlatforms GetCurrentPlatform()
    {
        if (OperatingSystem.IsWindows()) return TestPlatforms.Windows;
        if (OperatingSystem.IsMacOS()) return TestPlatforms.MacOS;
        if (OperatingSystem.IsLinux()) return TestPlatforms.Linux;
        return TestPlatforms.None;
    }
}
```

### 6.2 Use Test Collections for Shared Setup

```csharp
// Define collection
[CollectionDefinition("Default")]
public class DefaultCollection : ICollectionFixture<DefaultAppFixture>
{
    // This class has no code, it's just the collection definition
}

// Use collection in tests
[Collection("Default")]
public class ButtonTests : TestBase
{
    // Shares DefaultAppFixture with other tests in same collection
}
```

### 6.3 Always Use AutomationProperties

```xml
<!-- BAD: Relying only on Name -->
<Button Name="MyButton">Click Me</Button>

<!-- GOOD: Explicit AutomationId -->
<Button Name="MyButton"
        AutomationProperties.AutomationId="MyButton">
    Click Me
</Button>

<!-- BETTER: With accessibility support -->
<Button Name="MyButton"
        AutomationProperties.AutomationId="MyButton"
        AutomationProperties.HelpText="Performs the save operation">
    Click Me
</Button>
```

### 6.4 Handle Platform Differences Gracefully

```csharp
public static WindowChrome GetSystemChromeButtons(this AppiumWebElement window)
{
    if (OperatingSystem.IsMacOS())
    {
        // macOS has different chrome structure
        return GetMacOSChrome(window);
    }

    if (OperatingSystem.IsWindows())
    {
        // Windows uses TitleBar element
        return GetWindowsChrome(window);
    }

    throw new PlatformNotSupportedException(
        "Window chrome not supported on this platform");
}
```

### 6.5 Use Helper Extensions

```csharp
internal static class ElementExtensions
{
    // Get all child elements
    public static IReadOnlyList<AppiumWebElement> GetChildren(
        this AppiumWebElement element) =>
        element.FindElementsByXPath("*//*");

    // Safe element location
    public static AppiumWebElement? FindElementSafe(
        this AppiumDriver driver, string accessibilityId)
    {
        try
        {
            return driver.FindElementByAccessibilityId(accessibilityId);
        }
        catch (WebDriverException)
        {
            return null;
        }
    }

    // Check if element exists
    public static bool ElementExists(
        this AppiumDriver driver, string accessibilityId)
    {
        return driver.FindElementSafe(accessibilityId) != null;
    }
}
```

---

## 7. Limitations and Workarounds

### 7.1 Known Limitations

1. **Appium Desktop Instability**
   - Frequent test failures due to timing issues
   - Platform-specific quirks (especially macOS)
   - Abandoned WinAppDriver

2. **Performance**
   - Slower than headless testing
   - Cannot run tests in parallel easily
   - Requires actual UI rendering

3. **Platform Support**
   - Windows and macOS only
   - No Linux support
   - Different automation APIs per platform

4. **Setup Complexity**
   - Requires external driver installation
   - Platform-specific configuration
   - Complex CI/CD setup

### 7.2 Workarounds

**Problem:** MacOS timing issues
**Solution:** Implement retry logic with delays

```csharp
var retry = 0;
for (;;)
{
    try
    {
        var element = Session.FindElementByAccessibilityId("ElementId");
        element.Click();
        break;
    }
    catch (WebDriverException) when (retry++ < 3)
    {
        Thread.Sleep(1000);
    }
}
```

**Problem:** Element not found immediately
**Solution:** Use explicit waits

```csharp
var wait = new WebDriverWait(Session, TimeSpan.FromSeconds(10));
var element = wait.Until(driver =>
{
    try
    {
        return driver.FindElementByAccessibilityId("ElementId");
    }
    catch (NoSuchElementException)
    {
        return null;
    }
});
```

**Problem:** Platform-specific behavior
**Solution:** Use platform-specific test attributes

```csharp
[PlatformFact(TestPlatforms.Windows)]
public void WindowsSpecificTest() { }

[PlatformFact(TestPlatforms.MacOS)]
public void MacOSSpecificTest() { }
```

---

## 8. Headless Testing Alternative (Recommended)

Based on Avalonia team recommendations, headless testing is preferred over Appium for most scenarios.

### 8.1 Setup Headless Testing

**Install NuGet packages:**

```bash
dotnet add package Avalonia.Headless.XUnit
dotnet add package Avalonia.Themes.Fluent
```

**Create test application:**

```xml
<!-- App.axaml -->
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="Tests.App">
  <Application.Styles>
    <FluentTheme />
  </Application.Styles>
</Application>
```

```csharp
// App.axaml.cs
public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
```

**Configure test builder:**

```csharp
[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
```

### 8.2 Writing Headless Tests

```csharp
using Avalonia.Headless.XUnit;

[AvaloniaFact]
public void Should_Type_Text_Into_TextBox()
{
    // Arrange
    var textBox = new TextBox();
    var window = new Window { Content = textBox };

    // Act
    window.Show();
    textBox.Focus();
    window.KeyTextInput("Hello World");

    // Assert
    Assert.Equal("Hello World", textBox.Text);
}

[AvaloniaFact]
public void Should_Click_Button()
{
    // Arrange
    var button = new Button { Content = "Click Me" };
    var window = new Window { Content = button };
    var clicked = false;
    button.Click += (_, _) => clicked = true;

    // Act
    window.Show();
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    // Assert
    Assert.True(clicked);
}

[AvaloniaFact]
public void Should_Render_Correctly()
{
    // Arrange
    var button = new Button
    {
        Content = "Test Button",
        Width = 100,
        Height = 50
    };
    var window = new Window { Content = button };

    // Act
    window.Show();

    // Capture rendered frame (requires Skia renderer)
    var bitmap = window.CaptureRenderedFrame();

    // Assert
    Assert.NotNull(bitmap);
    // Can save or compare bitmap for visual regression testing
}
```

### 8.3 Interaction Helpers

```csharp
// Mouse interactions
window.MouseDown(new Point(50, 50), MouseButton.Left);
window.MouseUp(new Point(50, 50), MouseButton.Left);
window.MouseMove(new Point(100, 100));
window.MouseWheel(new Point(50, 50), new Vector(0, 120));

// Keyboard interactions
window.KeyPress(Key.Enter);
window.KeyRelease(Key.Enter);
window.KeyTextInput("Hello World");

// Focus management
control.Focus();

// Wait for UI updates
await Dispatcher.UIThread.InvokeAsync(() => { /* UI operation */ });
```

### 8.4 Advantages of Headless Testing

| Feature | Headless | Appium |
|---------|----------|--------|
| **Stability** | High | Low |
| **Speed** | Fast | Slow |
| **Parallelization** | Yes | Limited |
| **CI/CD** | Easy | Complex |
| **Platform Support** | All | Windows/macOS only |
| **Setup** | Simple | Complex |
| **Maintenance** | Active | Deprecated |

---

## 9. Example Test Code Snippets

### 9.1 Complete Button Test (Appium)

```csharp
using OpenQA.Selenium;
using Xunit;

namespace MakeItOffline.Tests.Integration.Appium
{
    [Collection("Default")]
    public class DownloadButtonTests : TestBase
    {
        public DownloadButtonTests(DefaultAppFixture fixture)
            : base(fixture, "Downloads")
        {
        }

        [Fact]
        public void AddDownloadButton_ShouldBeEnabled()
        {
            // Arrange
            var addButton = Session.FindElementByAccessibilityId("AddDownloadButton");

            // Assert
            Assert.NotNull(addButton);
            Assert.True(addButton.Enabled);
            Assert.Equal("Add Download", addButton.Text);
        }

        [Fact]
        public void AddDownloadButton_Click_ShouldOpenDialog()
        {
            // Arrange
            var addButton = Session.FindElementByAccessibilityId("AddDownloadButton");

            // Act
            addButton.Click();

            // Wait for dialog to appear
            var wait = new WebDriverWait(Session, TimeSpan.FromSeconds(5));
            var dialog = wait.Until(driver =>
                driver.FindElementByAccessibilityId("AddDownloadDialog"));

            // Assert
            Assert.NotNull(dialog);
            Assert.True(dialog.Displayed);
        }

        [PlatformFact(TestPlatforms.Windows)]
        public void CancelDownloadButton_ShouldHaveAcceleratorKey()
        {
            // Arrange
            var cancelButton = Session.FindElementByAccessibilityId("CancelDownloadButton");

            // Assert
            Assert.Equal("Ctrl+Shift+C", cancelButton.GetAttribute("AcceleratorKey"));
        }
    }
}
```

### 9.2 Complete Button Test (Headless)

```csharp
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace MakeItOffline.Tests.Integration.Headless
{
    public class DownloadButtonTests
    {
        [AvaloniaFact]
        public void AddDownloadButton_ShouldBeEnabled()
        {
            // Arrange
            var viewModel = new MainViewModel();
            var view = new MainView { DataContext = viewModel };
            var window = new Window { Content = view };

            // Act
            window.Show();
            var addButton = view.FindControl<Button>("AddDownloadButton");

            // Assert
            Assert.NotNull(addButton);
            Assert.True(addButton.IsEnabled);
            Assert.Equal("Add Download", addButton.Content);
        }

        [AvaloniaFact]
        public void AddDownloadButton_Click_ShouldInvokeCommand()
        {
            // Arrange
            var viewModel = new MainViewModel();
            var view = new MainView { DataContext = viewModel };
            var window = new Window { Content = view };
            var commandInvoked = false;

            viewModel.AddDownloadCommand = new RelayCommand(() =>
            {
                commandInvoked = true;
            });

            window.Show();
            var addButton = view.FindControl<Button>("AddDownloadButton");

            // Act
            addButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            // Assert
            Assert.True(commandInvoked);
        }

        [AvaloniaFact]
        public void DownloadProgressBar_ShouldUpdateCorrectly()
        {
            // Arrange
            var viewModel = new DownloadItemViewModel();
            var view = new DownloadItemView { DataContext = viewModel };
            var window = new Window { Content = view };

            window.Show();
            var progressBar = view.FindControl<ProgressBar>("DownloadProgressBar");

            // Act
            viewModel.Progress = 50;

            // Assert
            Assert.Equal(50, progressBar.Value);
        }
    }
}
```

### 9.3 Window Tests (Appium)

```csharp
[Collection("Default")]
public class MainWindowTests : TestBase
{
    public MainWindowTests(DefaultAppFixture fixture)
        : base(fixture, "Main")
    {
    }

    [Fact]
    public void MainWindow_ShouldHaveCorrectTitle()
    {
        // Arrange
        var window = Session.FindElementByAccessibilityId("MainWindow");

        // Assert
        Assert.Equal("Make-It-Offline", window.GetAttribute("Name"));
    }

    [PlatformFact(TestPlatforms.Windows)]
    public void WindowChrome_ShouldHaveMinimizeMaximizeClose()
    {
        // Arrange
        var window = Session.FindElementByAccessibilityId("MainWindow");
        var chrome = window.GetSystemChromeButtons();

        // Assert
        Assert.NotNull(chrome.CloseButton);
        Assert.NotNull(chrome.MinimizeButton);
        Assert.NotNull(chrome.MaximizeButton);
        Assert.True(chrome.CloseButton.Enabled);
    }

    [Fact]
    public void WindowResize_ShouldUpdateClientSize()
    {
        // Arrange
        var window = Session.FindElementByAccessibilityId("MainWindow");
        var originalSize = window.Size;

        // Act
        Session.Manage().Window.Size = new System.Drawing.Size(800, 600);

        // Assert
        var newSize = window.Size;
        Assert.NotEqual(originalSize.Width, newSize.Width);
        Assert.NotEqual(originalSize.Height, newSize.Height);
    }
}
```

---

## 10. Comparison with Current Headless Approach

### 10.1 Feature Comparison

| Feature | Appium | Headless (Current) |
|---------|--------|-------------------|
| **Test Speed** | Slow (2-5s per test) | Fast (<1s per test) |
| **Parallel Execution** | No | Yes |
| **CI/CD Setup** | Complex | Simple |
| **Element Location** | AccessibilityId | Direct control reference |
| **Visual Verification** | Screenshots | Optional Skia rendering |
| **Platform Testing** | Real OS APIs | Simulated |
| **Maintenance** | High | Low |
| **Stability** | Low | High |

### 10.2 When to Use Each Approach

**Use Appium when:**
- Testing platform-specific native UI (window chrome, tray icons)
- Verifying OS-level integration
- Testing actual screen positioning
- Need to test on real platform automation APIs
- Specific regulatory requirement for "real UI" testing

**Use Headless testing when:**
- Testing application logic and UI behavior
- Running tests in CI/CD
- Need fast feedback during development
- Testing UI interactions and state management
- Want to run tests in parallel
- Cross-platform testing without multiple test machines

### 10.3 Hybrid Approach (Recommended)

For Make-It-Offline, use a **hybrid testing strategy:**

1. **Primary: Headless Testing (95% of tests)**
   - All unit tests for ViewModels
   - UI interaction tests
   - Download manager behavior
   - Queue management
   - Search functionality
   - Settings management

2. **Secondary: Appium Testing (5% of tests)**
   - Window positioning and chrome
   - Native context menus
   - System tray integration
   - Platform-specific features

3. **Test Organization:**

```
tests/
├── MakeItOffline.Tests/              # Unit tests
│   ├── Services/
│   ├── ViewModels/
│   └── Models/
├── MakeItOffline.Tests.Integration/  # Headless integration tests
│   ├── UI/
│   ├── Downloads/
│   └── Search/
└── MakeItOffline.Tests.Appium/       # Platform-specific Appium tests
    ├── Windows/
    └── MacOS/
```

---

## 11. Implementation Recommendations

### 11.1 For Make-It-Offline

Based on project requirements and analysis:

1. **Primary Testing Framework: Avalonia Headless**
   - Fast, stable, maintainable
   - Aligns with project goal of high code coverage (80%+)
   - Works in CI/CD without complex setup
   - Supports parallel test execution

2. **Limited Appium Usage**
   - Only for critical platform-specific features
   - Native window management
   - System tray icon testing
   - Context menu validation

3. **Prioritize Test Coverage:**
   ```
   - Download Service: Headless tests
   - Queue Management: Headless tests
   - Search Functionality: Headless tests
   - Settings Persistence: Headless tests
   - UI Interactions: Headless tests
   - Window Chrome: Appium tests (Windows/macOS specific)
   - System Tray: Appium tests (platform-specific)
   ```

### 11.2 Next Steps

1. **Immediate (Phase 1):**
   - Set up Avalonia Headless testing framework
   - Create test infrastructure (TestBase, fixtures)
   - Write tests for existing functionality (DownloadService, Settings)
   - Add AutomationProperties to all UI elements

2. **Short-term (Phase 2):**
   - Achieve 80%+ test coverage with headless tests
   - Add Appium tests for critical platform features
   - Set up CI/CD pipeline with headless tests
   - Document testing patterns and guidelines

3. **Long-term (Phase 3+):**
   - Add visual regression testing with screenshot comparison
   - Implement performance benchmarks in tests
   - Create E2E test scenarios
   - Add load testing for queue management

### 11.3 Required Changes

**Add to all XAML views:**

```xml
<!-- Before -->
<Button Name="AddButton" Command="{Binding AddCommand}">
    Add Download
</Button>

<!-- After -->
<Button Name="AddButton"
        AutomationProperties.AutomationId="AddDownloadButton"
        AutomationProperties.HelpText="Opens the Add Download dialog"
        Command="{Binding AddCommand}">
    Add Download
</Button>
```

**Add test projects:**

```bash
# Create headless test project
dotnet new xunit -n MakeItOffline.Tests.Integration
cd MakeItOffline.Tests.Integration
dotnet add package Avalonia.Headless.XUnit
dotnet add package Avalonia.Themes.Fluent

# Create Appium test project (optional, future)
dotnet new xunit -n MakeItOffline.Tests.Appium
cd MakeItOffline.Tests.Appium
dotnet add package Appium.WebDriver --version 4.4.0
```

---

## 12. Resources and References

### 12.1 Official Documentation

- [Avalonia Headless Platform](https://docs.avaloniaui.net/docs/concepts/headless/)
- [Headless Testing with XUnit](https://docs.avaloniaui.net/docs/concepts/headless/headless-xunit)
- [Headless Testing with NUnit](https://docs.avaloniaui.net/docs/concepts/headless/headless-nunit)
- [Avalonia AutomationProperties](https://docs.avaloniaui.net/docs/basics/user-interface/controls/automation-properties)

### 12.2 GitHub Resources

- [Avalonia IntegrationTests.Appium](https://github.com/AvaloniaUI/Avalonia/tree/master/tests/Avalonia.IntegrationTests.Appium)
- [Appium Testing Discussion](https://github.com/AvaloniaUI/Avalonia/discussions/12645)
- [IntegrationTestApp Sample](https://github.com/AvaloniaUI/Avalonia/tree/master/samples/IntegrationTestApp)

### 12.3 Related Libraries

- [Appium WebDriver](https://www.nuget.org/packages/Appium.WebDriver)
- [Avalonia.Headless.XUnit](https://www.nuget.org/packages/Avalonia.Headless.XUnit)
- [Avalonia.Headless.NUnit](https://www.nuget.org/packages/Avalonia.Headless.NUnit)

### 12.4 Community Resources

- [Alternative Avalonia UI Testing Library](https://github.com/alexandrehtrb/Avalonia.Markup.Declarative.AvaloniaUITestsEmulator)
- [UI Testing Blog Post](https://dev.to/ingvarx/how-to-automate-ui-testing-in-avaloniaui-app-4an4)
- [Headless Testing for WPF/XPF](https://avaloniaui.net/blog/exploring-headless-testing-for-xpf-and-wpf-applications)

---

## 13. Conclusion

### Key Takeaways

1. **Appium testing in Avalonia is available but not recommended** as the primary testing approach due to stability issues, platform limitations, and maintenance concerns.

2. **Headless testing is the recommended approach** by the Avalonia team for the majority of UI tests. It provides better stability, speed, and maintainability.

3. **Use a hybrid approach:** Headless testing for application logic and UI behavior, Appium for critical platform-specific features.

4. **AutomationProperties are essential** for both Appium and accessibility - add them to all interactive UI elements.

5. **Invest in headless testing first** to achieve the project goal of 80%+ test coverage, then add selective Appium tests for platform-specific validation.

### Decision for Make-It-Offline

**Adopt Avalonia Headless Testing as the primary testing framework**, with limited Appium testing reserved for platform-specific features that cannot be adequately tested in headless mode.

This decision aligns with:
- Project goal of 80%+ test coverage
- Need for fast, reliable CI/CD pipeline
- Cross-platform development requirements
- Resource constraints (simpler setup and maintenance)
- Avalonia team recommendations

**Next immediate action:** Set up Avalonia.Headless.XUnit infrastructure and begin writing tests for existing DownloadService and Settings functionality.

---

**Document Version:** 1.0
**Last Updated:** 2025-10-15
**Author:** Research based on Avalonia official documentation and source code
**Status:** Complete - Ready for implementation decisions
