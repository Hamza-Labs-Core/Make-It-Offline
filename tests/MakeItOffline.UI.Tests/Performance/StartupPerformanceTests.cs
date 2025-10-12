using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;
using Xunit;
using Xunit.Abstractions;

namespace MakeItOffline.UI.Tests.Performance;

/// <summary>
/// Startup performance tests to ensure fast application launch
/// Target: < 2 seconds cold start (ROADMAP.md success metric)
/// </summary>
public class StartupPerformanceTests : AvaloniaTestBase
{
    private readonly ITestOutputHelper _output;

    public StartupPerformanceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [AvaloniaFact]
    public async Task MainWindow_ColdStart_ShouldComplete()
    {
        // Arrange & Act - Measure time from construction to render
        var stopwatch = Stopwatch.StartNew();

        var window = RunOnUIThread(() =>
        {
            var w = new MainWindow();
            // Window is "shown" in headless mode
            return w;
        });

        WaitForIdle();
        stopwatch.Stop();

        // Assert - Target: < 2 seconds (from ROADMAP.md)
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(2000,
            $"Cold start took {stopwatch.ElapsedMilliseconds}ms, target is < 2000ms (ROADMAP.md goal)");

        _output.WriteLine($"MainWindow cold start: {stopwatch.ElapsedMilliseconds}ms (target: < 2000ms)");
    }

    [AvaloniaFact]
    public async Task MainWindow_WarmStart_ShouldComplete()
    {
        // Arrange - Pre-create one window to "warm up" the system
        var warmupWindow = RunOnUIThread(() => new MainWindow());
        WaitForIdle();

        // Act - Measure second window creation (warm start)
        var stopwatch = Stopwatch.StartNew();

        var window = RunOnUIThread(() => new MainWindow());
        WaitForIdle();

        stopwatch.Stop();

        // Assert - Warm start should be much faster
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(500,
            $"Warm start took {stopwatch.ElapsedMilliseconds}ms, should be < 500ms");

        _output.WriteLine($"MainWindow warm start: {stopwatch.ElapsedMilliseconds}ms");
    }

    [AvaloniaFact]
    public async Task MainWindow_WithExistingData_ShouldComplete()
    {
        // Arrange - Create ViewModel with some existing data
        var viewModel = new MainWindowViewModel();

        // Simulate existing downloads (like loading from database)
        for (int i = 0; i < 50; i++)
        {
            viewModel.DownloadItems.Add(new DownloadItem
            {
                Url = $"https://example.com/video{i}",
                Title = $"Existing Download {i}",
                Status = i % 3 == 0 ? DownloadStatus.Complete : DownloadStatus.Queued,
                Progress = i % 3 == 0 ? 100 : 0,
                AddedDate = DateTime.UtcNow.AddDays(-i)
            });
        }

        // Act - Measure window creation with data
        var stopwatch = Stopwatch.StartNew();

        var window = RunOnUIThread(() =>
        {
            var w = new MainWindow
            {
                DataContext = viewModel
            };
            return w;
        });

        WaitForIdle();
        stopwatch.Stop();

        // Assert - Should still meet startup target with data
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(3000,
            $"Startup with 50 existing downloads took {stopwatch.ElapsedMilliseconds}ms, should be < 3000ms");

        _output.WriteLine($"MainWindow with 50 downloads: {stopwatch.ElapsedMilliseconds}ms");
    }

    [AvaloniaFact]
    public async Task SettingsWindow_Startup_ShouldComplete()
    {
        // Arrange & Act
        var stopwatch = Stopwatch.StartNew();

        var window = RunOnUIThread(() => new SettingsWindow());
        WaitForIdle();

        stopwatch.Stop();

        // Assert
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(1000,
            $"SettingsWindow startup took {stopwatch.ElapsedMilliseconds}ms, should be < 1000ms");

        _output.WriteLine($"SettingsWindow startup: {stopwatch.ElapsedMilliseconds}ms");
    }

    [AvaloniaFact]
    public async Task ViewModel_Initialization_ShouldBeQuick()
    {
        // Arrange & Act - Measure ViewModel creation time
        var stopwatch = Stopwatch.StartNew();

        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        WaitForIdle();

        stopwatch.Stop();

        // Assert
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(500,
            $"ViewModel initialization took {stopwatch.ElapsedMilliseconds}ms, should be < 500ms");

        _output.WriteLine($"MainWindowViewModel initialization: {stopwatch.ElapsedMilliseconds}ms");
    }

    [AvaloniaFact]
    public async Task LibraryViewModel_Initialization_ShouldBeQuick()
    {
        // Arrange & Act
        var stopwatch = Stopwatch.StartNew();

        var viewModel = RunOnUIThread(() => new LibraryViewModel());
        WaitForIdle();

        // Wait for async initialization
        await Task.Delay(100);

        stopwatch.Stop();

        // Assert
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(1000,
            $"LibraryViewModel initialization took {stopwatch.ElapsedMilliseconds}ms, should be < 1000ms");

        _output.WriteLine($"LibraryViewModel initialization: {stopwatch.ElapsedMilliseconds}ms");
    }
}
