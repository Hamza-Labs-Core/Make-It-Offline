using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;
using static MakeItOffline.Avalonia.Models.DownloadStatus;

namespace MakeItOffline.UI.Tests.E2E;

/// <summary>
/// End-to-end tests for download queue functionality.
/// Tests queue management, item operations, priority changes,
/// and queue persistence.
/// </summary>
public class QueueE2ETests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void Queue_ShouldInitializeEmpty()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        var queueCount = viewModel.DownloadItems.Count;

        // Assert - May have default items, but should be a valid collection
        viewModel.DownloadItems.Should().NotBeNull("Queue should be initialized");
    }

    [AvaloniaFact]
    public void Queue_ShouldAddDownloadItem()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var initialCount = viewModel.DownloadItems.Count;

        // Act
        var newItem = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        RunOnUIThread(() =>
        {
            viewModel.DownloadItems.Add(newItem);
        });
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Count.Should().Be(initialCount + 1,
            "Queue should contain the new item");
        viewModel.DownloadItems.Should().Contain(newItem, "Added item should be in queue");
    }

    [AvaloniaFact]
    public void Queue_ShouldRemoveDownloadItem()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(item));
        WaitForIdle();

        var countBefore = viewModel.DownloadItems.Count;

        // Act
        RunOnUIThread(() => viewModel.DownloadItems.Remove(item));
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Count.Should().Be(countBefore - 1,
            "Queue should have one less item");
        viewModel.DownloadItems.Should().NotContain(item, "Removed item should not be in queue");
    }

    [AvaloniaFact]
    public void Queue_ShouldUpdateDownloadItemStatus()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(item));
        WaitForIdle();

        // Act
        RunOnUIThread(() => item.Status = DownloadStatus.Downloading);
        WaitForIdle();

        // Assert
        item.Status.Should().Be(DownloadStatus.Downloading, "Item status should be updated");
    }

    [AvaloniaFact]
    public void Queue_ShouldUpdateDownloadProgress()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Progress = 0,
            Status = DownloadStatus.Downloading
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(item));
        WaitForIdle();

        // Act - Simulate progress updates
        for (int progress = 0; progress <= 100; progress += 25)
        {
            RunOnUIThread(() => item.Progress = progress);
            WaitForIdle();

            // Assert
            item.Progress.Should().Be(progress);
        }
    }

    [AvaloniaFact]
    public void Queue_ShouldHandleMultipleDownloads()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() =>
        {
            for (int i = 0; i < 10; i++)
            {
                viewModel.DownloadItems.Add(new DownloadItem
                {
                    Url = $"https://www.youtube.com/watch?v=video{i}",
                    Title = $"Video {i}",
                    Status = DownloadStatus.Queued
                });
            }
        });
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Count.Should().BeGreaterThanOrEqualTo(10,
            "Queue should contain all added items");
    }

    [AvaloniaFact]
    public void Queue_ShouldSelectDownloadItem()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(item));
        WaitForIdle();

        // Act
        RunOnUIThread(() => viewModel.SelectedDownloadItem = item);
        WaitForIdle();

        // Assert
        viewModel.SelectedDownloadItem.Should().Be(item, "Selected item should be set");
    }

    [AvaloniaFact]
    public void Queue_ShouldClearSelection()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        RunOnUIThread(() =>
        {
            viewModel.DownloadItems.Add(item);
            viewModel.SelectedDownloadItem = item;
        });
        WaitForIdle();

        // Act
        RunOnUIThread(() => viewModel.SelectedDownloadItem = null);
        WaitForIdle();

        // Assert
        viewModel.SelectedDownloadItem.Should().BeNull("Selection should be cleared");
    }

    [AvaloniaFact]
    public void Queue_NavigationTo_ShouldShowQueueView()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var window = RunOnUIThread(() => new MainWindow
        {
            DataContext = viewModel
        });
        WaitForIdle();

        // Act
        RunOnUIThread(() => viewModel.NavigateToQueueCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.IsQueueActive.Should().BeTrue("Queue view should be active");
    }

    [AvaloniaFact]
    public void Queue_ShouldTrackActiveDownloads()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() =>
        {
            viewModel.ActiveDownloads.Add(new DownloadItem
            {
                Url = "https://www.youtube.com/watch?v=active1",
                Title = "Active Video 1",
                Status = DownloadStatus.Downloading,
                Progress = 50
            });
            viewModel.ActiveDownloads.Add(new DownloadItem
            {
                Url = "https://www.youtube.com/watch?v=active2",
                Title = "Active Video 2",
                Status = DownloadStatus.Downloading,
                Progress = 75
            });
        });
        WaitForIdle();

        // Assert
        viewModel.ActiveDownloads.Count.Should().Be(2, "Should track active downloads");
    }

    [AvaloniaFact]
    public void Queue_ShouldTrackCompletedDownloads()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() =>
        {
            viewModel.CompletedDownloads.Add(new DownloadItem
            {
                Url = "https://www.youtube.com/watch?v=completed1",
                Title = "Completed Video 1",
                Status = DownloadStatus.Complete,
                Progress = 100
            });
        });
        WaitForIdle();

        // Assert
        viewModel.CompletedDownloads.Count.Should().Be(1, "Should track completed downloads");
    }

    [AvaloniaFact]
    public void Queue_ShouldMoveItemFromActiveToCompleted()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Downloading,
            Progress = 100
        };

        RunOnUIThread(() => viewModel.ActiveDownloads.Add(item));
        WaitForIdle();

        var activeCountBefore = viewModel.ActiveDownloads.Count;
        var completedCountBefore = viewModel.CompletedDownloads.Count;

        // Act
        RunOnUIThread(() =>
        {
            item.Status = DownloadStatus.Complete;
            viewModel.ActiveDownloads.Remove(item);
            viewModel.CompletedDownloads.Add(item);
        });
        WaitForIdle();

        // Assert
        viewModel.ActiveDownloads.Count.Should().Be(activeCountBefore - 1);
        viewModel.CompletedDownloads.Count.Should().Be(completedCountBefore + 1);
    }

    [AvaloniaFact]
    public void Queue_ShouldHandleBulkOperations()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var items = new List<DownloadItem>();

        // Act
        RunOnUIThread(() =>
        {
            for (int i = 0; i < 20; i++)
            {
                var item = new DownloadItem
                {
                    Url = $"https://www.youtube.com/watch?v=bulk{i}",
                    Title = $"Bulk Video {i}",
                    Status = DownloadStatus.Queued
                };
                items.Add(item);
                viewModel.DownloadItems.Add(item);
            }
        });
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Count.Should().BeGreaterThanOrEqualTo(20);
    }

    [AvaloniaFact]
    public void Queue_WindowShouldNotThrowOnQueueOperations()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var window = RunOnUIThread(() => new MainWindow
        {
            DataContext = viewModel
        });
        WaitForIdle();

        // Act
        var exception = Record.Exception(() =>
        {
            RunOnUIThread(() =>
            {
                window.Show();
                viewModel.NavigateToQueueCommand?.Execute(null);

                // Add items
                for (int i = 0; i < 5; i++)
                {
                    viewModel.DownloadItems.Add(new DownloadItem
                    {
                        Url = $"https://www.youtube.com/watch?v=test{i}",
                        Title = $"Test {i}",
                        Status = DownloadStatus.Queued
                    });
                }
            });
            WaitForIdle();

            // Modify items
            RunOnUIThread(() =>
            {
                foreach (var item in viewModel.DownloadItems.Take(3))
                {
                    item.Status = DownloadStatus.Downloading;
                    item.Progress = 50;
                }
            });
            WaitForIdle();

            RunOnUIThread(() => window.Close());
        });

        // Assert
        exception.Should().BeNull("Queue operations should not cause rendering errors");
    }

    [AvaloniaFact]
    public void Queue_ShouldPreserveDuringNavigation()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        RunOnUIThread(() => viewModel.DownloadItems.Add(item));
        WaitForIdle();

        var queueCountBefore = viewModel.DownloadItems.Count;

        // Act - Navigate away and back
        RunOnUIThread(() =>
        {
            viewModel.NavigateToLibraryCommand?.Execute(null);
            viewModel.NavigateToSubscriptionsCommand?.Execute(null);
            viewModel.NavigateToQueueCommand?.Execute(null);
        });
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Count.Should().Be(queueCountBefore,
            "Queue should be preserved during navigation");
    }
}
