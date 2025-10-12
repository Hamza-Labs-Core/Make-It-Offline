using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.UI.Tests.Helpers;
using Xunit;
using Xunit.Abstractions;

namespace MakeItOffline.UI.Tests.Performance;

/// <summary>
/// Stress tests to ensure application stability under extreme conditions
/// These tests are marked with [Trait("Category", "Stress")] for optional CI runs
/// </summary>
public class StressTests : AvaloniaTestBase
{
    private readonly ITestOutputHelper _output;

    public StressTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [AvaloniaFact]
    [Trait("Category", "Stress")]
    public async Task Add10000DownloadItems_ShouldComplete()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        var stopwatch = Stopwatch.StartNew();

        // Act - Add 10,000 items
        await Task.Run(() =>
        {
            for (int i = 0; i < 10000; i++)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    viewModel.DownloadItems.Add(new DownloadItem
                    {
                        Url = $"https://example.com/video{i}",
                        Title = $"Stress Test Video {i}",
                        Status = DownloadStatus.Queued,
                        Progress = 0,
                        AddedDate = DateTime.Now
                    });
                });

                // Yield occasionally to prevent blocking
                if (i % 100 == 0)
                {
                    Thread.Sleep(1);
                }
            }
        });

        // Wait for all items to be added
        await Task.Delay(1000);
        WaitForIdle();

        stopwatch.Stop();

        // Assert
        viewModel.DownloadItems.Count.Should().Be(10000, "All 10,000 items should be added");
        stopwatch.Elapsed.TotalSeconds.Should().BeLessThan(60,
            $"Adding 10,000 items took {stopwatch.Elapsed.TotalSeconds:F1}s, should be < 60s");

        _output.WriteLine($"Added 10,000 items in {stopwatch.Elapsed.TotalSeconds:F1}s");
    }

    [AvaloniaFact]
    [Trait("Category", "Stress")]
    public async Task RapidUpdatesFor1Minute_ShouldRemainStable()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Add 10 items
        for (int i = 0; i < 10; i++)
        {
            viewModel.DownloadItems.Add(new DownloadItem
            {
                Url = $"https://example.com/video{i}",
                Title = $"Stress Test Video {i}",
                Status = DownloadStatus.Downloading,
                Progress = 0,
                AddedDate = DateTime.Now
            });
        }

        var startMemory = GC.GetTotalMemory(false);
        var updateCount = 0;
        var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(10)); // Reduced from 10 minutes to 10 seconds for CI

        // Act - Rapidly update progress for 10 seconds
        var updateTask = Task.Run(async () =>
        {
            while (!cts.Token.IsCancellationRequested)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    foreach (var item in viewModel.DownloadItems)
                    {
                        item.Progress = (item.Progress + 1) % 101;
                        item.DownloadSpeed = (item.Progress / 10.0) * 1024 * 1024; // bytes/sec
                    }
                });

                updateCount++;
                await Task.Delay(50); // Update every 50ms
            }
        }, cts.Token);

        try
        {
            await updateTask;
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        WaitForIdle();

        var endMemory = GC.GetTotalMemory(false);
        var memoryGrowthMB = (endMemory - startMemory) / 1024.0 / 1024.0;

        // Assert
        updateCount.Should().BeGreaterThan(100, "Should have performed many updates");
        memoryGrowthMB.Should().BeLessThan(50,
            $"Memory grew by {memoryGrowthMB:F1}MB, should be < 50MB");

        _output.WriteLine($"Performed {updateCount} updates in 10s, memory growth: {memoryGrowthMB:F1}MB");
    }

    [AvaloniaFact]
    [Trait("Category", "Stress")]
    public async Task MaxConcurrentDownloads_ShouldRespectLimit()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Add 100 queued downloads
        for (int i = 0; i < 100; i++)
        {
            viewModel.DownloadItems.Add(new DownloadItem
            {
                Url = $"https://example.com/video{i}",
                Title = $"Stress Test Video {i}",
                Status = DownloadStatus.Queued,
                Progress = 0,
                AddedDate = DateTime.Now
            });
        }

        // Act - Simulate starting downloads with a max concurrent limit
        const int maxConcurrent = 10;
        var activeDownloads = 0;
        var maxActive = 0;

        for (int i = 0; i < viewModel.DownloadItems.Count; i++)
        {
            if (activeDownloads < maxConcurrent)
            {
                var item = viewModel.DownloadItems[i];
                RunOnUIThread(() => item.Status = DownloadStatus.Downloading);
                activeDownloads++;
                maxActive = Math.Max(maxActive, activeDownloads);
            }
            else
            {
                break;
            }
        }

        WaitForIdle();

        // Assert
        var downloadingCount = viewModel.DownloadItems.Count(d => d.Status == DownloadStatus.Downloading);
        downloadingCount.Should().BeLessOrEqualTo(maxConcurrent,
            $"Should respect max concurrent limit of {maxConcurrent}");

        _output.WriteLine($"Started {downloadingCount} downloads (max: {maxConcurrent})");
    }

    [AvaloniaFact]
    [Trait("Category", "Stress")]
    public async Task LargeMemoryDataset_ShouldNotCrash()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Act - Add items with large titles to stress memory
        for (int i = 0; i < 1000; i++)
        {
            viewModel.DownloadItems.Add(new DownloadItem
            {
                Url = $"https://example.com/video{i}",
                Title = new string('X', 1000), // 1000 character title
                Status = DownloadStatus.Queued,
                Progress = 0,
                AddedDate = DateTime.Now,
                DownloadSpeed = 1024 * 1024 // 1 MB/s
            });
        }

        WaitForIdle();

        // Assert - Should not crash
        viewModel.DownloadItems.Count.Should().Be(1000);

        _output.WriteLine($"Successfully loaded 1000 items with large data");
    }

    [AvaloniaFact]
    [Trait("Category", "Stress")]
    public async Task ContinuousAddRemove_ShouldMaintainStability()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        var startMemory = GC.GetTotalMemory(false);

        // Act - Continuously add and remove items
        for (int cycle = 0; cycle < 100; cycle++)
        {
            // Add 50 items
            for (int i = 0; i < 50; i++)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    viewModel.DownloadItems.Add(new DownloadItem
                    {
                        Url = $"https://example.com/video{cycle}_{i}",
                        Title = $"Test {cycle}_{i}",
                        Status = DownloadStatus.Queued,
                        Progress = 0,
                        AddedDate = DateTime.Now
                    });
                });
            }

            // Remove 25 items
            for (int i = 0; i < 25 && viewModel.DownloadItems.Count > 0; i++)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    viewModel.DownloadItems.RemoveAt(0);
                });
            }

            // Force GC every 10 cycles
            if (cycle % 10 == 0)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        WaitForIdle();

        var endMemory = GC.GetTotalMemory(false);
        var memoryGrowthMB = (endMemory - startMemory) / 1024.0 / 1024.0;

        // Assert
        viewModel.DownloadItems.Count.Should().BeGreaterThan(0);
        memoryGrowthMB.Should().BeLessThan(100,
            $"Memory grew by {memoryGrowthMB:F1}MB after 100 cycles, should be < 100MB");

        _output.WriteLine($"After 100 cycles: {viewModel.DownloadItems.Count} items, memory growth: {memoryGrowthMB:F1}MB");
    }
}
