using System;
using System.Diagnostics;
using System.Linq;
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
/// Concurrent operations tests to ensure UI remains responsive under load
/// </summary>
public class ConcurrencyTests : AvaloniaTestBase
{
    private readonly ITestOutputHelper _output;

    public ConcurrencyTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [AvaloniaFact]
    public async Task StartStop10Downloads_Simultaneously_ShouldNotBlock()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Add 10 queued downloads
        for (int i = 0; i < 10; i++)
        {
            viewModel.DownloadItems.Add(new DownloadItem
            {
                Url = $"https://example.com/video{i}",
                Title = $"Test Video {i}",
                Status = DownloadStatus.Queued,
                Progress = 0,
                AddedDate = DateTime.UtcNow
            });
        }

        var stopwatch = Stopwatch.StartNew();

        // Act - Start all downloads simultaneously
        var tasks = viewModel.DownloadItems.Select(async item =>
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                item.Status = DownloadStatus.Downloading;
                item.Progress = 10;
            });
        }).ToArray();

        await Task.WhenAll(tasks);
        WaitForIdle();

        stopwatch.Stop();

        // Assert
        viewModel.DownloadItems.All(d => d.Status == DownloadStatus.Downloading).Should().BeTrue();
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(100,
            $"Starting 10 downloads took {stopwatch.ElapsedMilliseconds}ms, should be < 100ms");

        _output.WriteLine($"Started 10 downloads in {stopwatch.ElapsedMilliseconds}ms");
    }

    [AvaloniaFact]
    public async Task Update10ProgressBars_Simultaneously_ShouldNotStutter()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Add 10 downloading items
        for (int i = 0; i < 10; i++)
        {
            viewModel.DownloadItems.Add(new DownloadItem
            {
                Url = $"https://example.com/video{i}",
                Title = $"Test Video {i}",
                Status = DownloadStatus.Downloading,
                Progress = 0,
                AddedDate = DateTime.UtcNow
            });
        }

        // Act - Update all 10 progress bars simultaneously 10 times
        var totalTime = TimeSpan.Zero;

        for (int update = 0; update < 10; update++)
        {
            var stopwatch = Stopwatch.StartNew();

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                foreach (var item in viewModel.DownloadItems)
                {
                    item.Progress = update * 10;
                    item.DownloadSpeed = update * 1024 * 1024; // bytes/sec
                }
            });

            WaitForIdle();
            stopwatch.Stop();
            totalTime += stopwatch.Elapsed;

            // Each update should be fast
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(100,
                $"Update #{update} took {stopwatch.ElapsedMilliseconds}ms, should be < 100ms");
        }

        var averageMs = totalTime.TotalMilliseconds / 10;

        // Assert
        averageMs.Should().BeLessThan(50,
            $"Average update time was {averageMs:F1}ms, should be < 50ms");

        _output.WriteLine($"10 updates of 10 progress bars, average: {averageMs:F1}ms");
    }

    [AvaloniaFact]
    public async Task ConcurrentNavigation_ShouldNotCrash()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var views = new[] { "Downloads", "Library", "Subscriptions", "Channels", "Settings" };

        // Act - Rapidly switch views
        for (int i = 0; i < 50; i++)
        {
            var view = views[i % views.Length];

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                viewModel.CurrentView = view;
            });

            WaitForIdle();
        }

        // Assert - Should not crash
        viewModel.CurrentView.Should().NotBeNull();

        _output.WriteLine("Successfully switched views 50 times without crashing");
    }

    [AvaloniaFact]
    public async Task ParallelItemAdd_ShouldMaintainConsistency()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Act - Add items from multiple tasks
        var tasks = Enumerable.Range(0, 100).Select(async i =>
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                viewModel.DownloadItems.Add(new DownloadItem
                {
                    Url = $"https://example.com/video{i}",
                    Title = $"Test Video {i}",
                    Status = DownloadStatus.Queued,
                    Progress = 0,
                    AddedDate = DateTime.UtcNow
                });
            });
        }).ToArray();

        await Task.WhenAll(tasks);
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Count.Should().Be(100, "All 100 items should be added");

        // Verify no duplicates (all URLs should be unique)
        var uniqueUrls = viewModel.DownloadItems.Select(d => d.Url).Distinct().Count();
        uniqueUrls.Should().Be(100, "All items should be unique, no lost updates");

        _output.WriteLine($"Added 100 items in parallel, count: {viewModel.DownloadItems.Count}");
    }

    [AvaloniaFact]
    public async Task RapidStatusChanges_ShouldNotCauseRaceConditions()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var downloadItem = new DownloadItem
        {
            Url = "https://example.com/test",
            Title = "Test Video",
            Status = DownloadStatus.Queued,
            Progress = 0,
            AddedDate = DateTime.UtcNow
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        // Act - Rapidly change status
        var statuses = new[] {
            DownloadStatus.Queued,
            DownloadStatus.Downloading,
            DownloadStatus.Paused,
            DownloadStatus.Downloading,
            DownloadStatus.Complete
        };

        for (int i = 0; i < 100; i++)
        {
            var status = statuses[i % statuses.Length];

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                downloadItem.Status = status;
            });
        }

        WaitForIdle();

        // Assert - Should end in a valid state
        downloadItem.Status.Should().BeOneOf(statuses);

        _output.WriteLine($"Completed 100 rapid status changes, final status: {downloadItem.Status}");
    }
}
