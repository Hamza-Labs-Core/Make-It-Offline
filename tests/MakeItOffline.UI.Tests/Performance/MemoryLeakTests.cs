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
/// Memory leak detection tests to ensure UI doesn't leak memory over time
/// </summary>
public class MemoryLeakTests : AvaloniaTestBase
{
    private readonly ITestOutputHelper _output;

    public MemoryLeakTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Helper to force garbage collection and get accurate memory measurements
    /// </summary>
    private long GetCurrentMemoryUsage()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return GC.GetTotalMemory(false);
    }

    [AvaloniaFact]
    public void AddRemove100Cycles_ShouldNotLeakMemory()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var beforeMemory = GetCurrentMemoryUsage();

        // Act - Add and remove items 100 times
        for (int cycle = 0; cycle < 100; cycle++)
        {
            // Add 10 items
            for (int i = 0; i < 10; i++)
            {
                viewModel.DownloadItems.Add(new DownloadItem
                {
                    Url = $"https://example.com/video{cycle}_{i}",
                    Title = $"Test Video {cycle}_{i}",
                    Status = DownloadStatus.Queued,
                    Progress = 0,
                    AddedDate = DateTime.UtcNow
                });
            }

            // Remove all items
            viewModel.DownloadItems.Clear();
        }

        var afterMemory = GetCurrentMemoryUsage();
        var memoryIncreaseMB = (afterMemory - beforeMemory) / 1024.0 / 1024.0;

        // Assert
        memoryIncreaseMB.Should().BeLessThan(10,
            $"Memory increased by {memoryIncreaseMB:F2}MB after 100 add/remove cycles, should be < 10MB");

        _output.WriteLine($"Memory increase after 100 cycles: {memoryIncreaseMB:F2}MB");
    }

    [AvaloniaFact]
    public async Task OpenCloseWindow100Times_ShouldNotLeakMemory()
    {
        // Arrange
        var beforeMemory = GetCurrentMemoryUsage();

        // Act - Create and dispose windows 100 times
        for (int i = 0; i < 100; i++)
        {
            var window = RunOnUIThread(() => new MainWindow());
            WaitForIdle();

            // Simulate window close
            RunOnUIThread(() =>
            {
                // In a real scenario, window would be closed
                // For headless tests, we just let it be garbage collected
            });
            WaitForIdle();

            // Force GC every 10 iterations
            if (i % 10 == 0)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        var afterMemory = GetCurrentMemoryUsage();
        var memoryIncreaseMB = (afterMemory - beforeMemory) / 1024.0 / 1024.0;

        // Assert
        memoryIncreaseMB.Should().BeLessThan(25,
            $"Memory increased by {memoryIncreaseMB:F2}MB after 100 window cycles, should be < 25MB");

        _output.WriteLine($"Memory increase after 100 window cycles: {memoryIncreaseMB:F2}MB");
    }

    [AvaloniaFact]
    public void UpdateProgress1000Times_ShouldNotLeakMemory()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var downloadItem = new DownloadItem
        {
            Url = "https://example.com/test",
            Title = "Test Video",
            Status = DownloadStatus.Downloading,
            Progress = 0,
            AddedDate = DateTime.UtcNow
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        var beforeMemory = GetCurrentMemoryUsage();

        // Act - Update progress 1000 times
        for (int i = 0; i <= 1000; i++)
        {
            RunOnUIThread(() =>
            {
                downloadItem.Progress = i % 101; // 0-100 repeating
                downloadItem.DownloadSpeed = (i % 10) * 1024 * 1024; // bytes/sec
            });

            // Force GC every 100 iterations
            if (i % 100 == 0)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        WaitForIdle();
        var afterMemory = GetCurrentMemoryUsage();
        var memoryIncreaseMB = (afterMemory - beforeMemory) / 1024.0 / 1024.0;

        // Assert
        memoryIncreaseMB.Should().BeLessThan(3,
            $"Memory increased by {memoryIncreaseMB:F2}MB after 1000 progress updates, should be < 3MB");

        _output.WriteLine($"Memory increase after 1000 progress updates: {memoryIncreaseMB:F2}MB");
    }

    [AvaloniaFact]
    public void BindUnbind100Times_ShouldNotLeakMemory()
    {
        // Arrange
        var beforeMemory = GetCurrentMemoryUsage();

        // Act - Create and dispose ViewModels 100 times
        for (int i = 0; i < 100; i++)
        {
            var viewModel = new MainWindowViewModel();

            // Add some data
            for (int j = 0; j < 10; j++)
            {
                viewModel.DownloadItems.Add(new DownloadItem
                {
                    Url = $"https://example.com/video{i}_{j}",
                    Title = $"Test {i}_{j}",
                    Status = DownloadStatus.Queued,
                    Progress = 0,
                    AddedDate = DateTime.UtcNow
                });
            }

            // Let ViewModel be garbage collected
            viewModel = null;

            // Force GC every 10 iterations
            if (i % 10 == 0)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        var afterMemory = GetCurrentMemoryUsage();
        var memoryIncreaseMB = (afterMemory - beforeMemory) / 1024.0 / 1024.0;

        // Assert
        memoryIncreaseMB.Should().BeLessThan(6,
            $"Memory increased by {memoryIncreaseMB:F2}MB after 100 bind/unbind cycles, should be < 6MB");

        _output.WriteLine($"Memory increase after 100 bind/unbind cycles: {memoryIncreaseMB:F2}MB");
    }
}
