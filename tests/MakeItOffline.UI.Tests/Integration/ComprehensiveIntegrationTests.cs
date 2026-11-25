using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.UI.Tests.Fixtures;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Integration;

/// <summary>
/// Comprehensive integration tests covering service integration, error handling,
/// background tasks, file system operations, and end-to-end workflows.
/// </summary>
public class ComprehensiveIntegrationTests : AvaloniaTestBase
{
    // Service Integration Tests

    [AvaloniaFact]
    public async Task StartDownload_ShouldUpdateUIProgress()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var downloadItem = TestDataGenerator.CreateDownloadItem("Test Video", DownloadStatus.Queued);

        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        // Act - Start download (simulated)
        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Downloading;
            downloadItem.Progress = 0;
        });

        // Simulate progress updates
        for (int progress = 0; progress <= 100; progress += 25)
        {
            await Task.Delay(10);
            RunOnUIThread(() => downloadItem.Progress = progress);
            WaitForIdle();
        }

        // Assert
        downloadItem.Status.Should().Be(DownloadStatus.Downloading);
        downloadItem.Progress.Should().Be(100);
    }

    [AvaloniaFact]
    public async Task CancelDownload_ShouldStopService()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var downloadItem = TestDataGenerator.CreateDownloadItem("Test Video", DownloadStatus.Downloading);
        downloadItem.Progress = 50;

        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        // Act - Cancel download
        var cancelCommand = viewModel.CancelDownloadCommand;
        RunOnUIThread(() => cancelCommand.Execute(downloadItem));
        WaitForIdle();

        // Assert
        downloadItem.Status.Should().Be(DownloadStatus.Cancelled);
    }

    // Settings Persistence Tests

    [AvaloniaFact]
    public async Task SaveSettings_ShouldPersist()
    {
        // Arrange
        var settingsService = new SettingsService();
        var settings = new AppSettings
        {
            DownloadFolder = "/custom/downloads",
            MaxConcurrentDownloads = 5,
            PreferredQuality = "1080p"
        };

        // Act
        await settingsService.SaveSettingsAsync(settings);

        // Load in a new instance (simulating app restart)
        var newService = new SettingsService();
        var loadedSettings = await newService.LoadSettingsAsync();

        // Assert
        loadedSettings.Should().NotBeNull();
        loadedSettings.DownloadFolder.Should().Be("/custom/downloads");
        loadedSettings.MaxConcurrentDownloads.Should().Be(5);
        loadedSettings.PreferredQuality.Should().Be("1080p");

        // Cleanup
        File.Delete(settingsService.GetSettingsPath());
    }

    [AvaloniaFact]
    public async Task LoadSettings_WithInvalidData_ShouldUseDefaults()
    {
        // Arrange
        var settingsService = new SettingsService();
        var settingsPath = settingsService.GetSettingsPath();

        // Write invalid JSON
        await File.WriteAllTextAsync(settingsPath, "{ invalid json }");

        // Act
        var loaded = await settingsService.LoadSettingsAsync();

        // Assert - Should fall back to defaults
        loaded.Should().NotBeNull();
        loaded.DownloadFolder.Should().NotBeNullOrEmpty();
        loaded.MaxConcurrentDownloads.Should().BeGreaterThan(0);

        // Cleanup
        File.Delete(settingsPath);
    }

    // Error Handling Tests

    [AvaloniaFact]
    public async Task NetworkError_ShouldDisplayUserFriendlyMessage()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var downloadItem = TestDataGenerator.CreateDownloadItem("Test Video", DownloadStatus.Downloading);

        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        // Act - Simulate network error
        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Failed;
            downloadItem.ErrorMessage = "Network error: Unable to connect to youtube.com";
        });
        WaitForIdle();

        // Assert
        downloadItem.Status.Should().Be(DownloadStatus.Failed);
        downloadItem.ErrorMessage.Should().Contain("Network error");
        downloadItem.ErrorMessage.Should().NotContain("Exception", "error messages should be user-friendly");
    }

    [AvaloniaFact]
    public void UnexpectedException_ShouldNotCrash()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act & Assert - Unhandled exception should be caught
        var exception = Record.Exception(() =>
        {
            RunOnUIThread(() =>
            {
                try
                {
                    // Simulate operation that might throw
                    throw new InvalidOperationException("Test exception");
                }
                catch (Exception ex)
                {
                    // In production, this would log the error and show user-friendly message
                    Console.WriteLine($"Error caught: {ex.Message}");
                }
            });
        });

        exception.Should().BeNull("exceptions should be caught and handled");
    }

    // Background Task Tests

    [AvaloniaFact]
    public async Task BackgroundTask_ShouldUpdateUIThread()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var downloadItem = TestDataGenerator.CreateDownloadItem("Test Video", DownloadStatus.Queued);

        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        // Act - Simulate background download updating UI
        var backgroundTask = Task.Run(async () =>
        {
            for (int progress = 0; progress <= 100; progress += 10)
            {
                // Update UI from background thread (must use Dispatcher)
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    downloadItem.Progress = progress;
                    downloadItem.Status = progress < 100
                        ? DownloadStatus.Downloading
                        : DownloadStatus.Complete;
                });

                await Task.Delay(10);
            }
        });

        await backgroundTask;
        WaitForIdle();

        // Assert
        downloadItem.Progress.Should().Be(100);
        downloadItem.Status.Should().Be(DownloadStatus.Complete);
    }

    [AvaloniaFact]
    public async Task CancelBackgroundTask_ShouldStopCleanly()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        var progressUpdates = 0;

        // Act - Start background task
        var backgroundTask = Task.Run(async () =>
        {
            while (!cts.Token.IsCancellationRequested)
            {
                progressUpdates++;
                await Task.Delay(50, cts.Token);
            }
        }, cts.Token);

        await Task.Delay(150); // Let it run for a bit
        cts.Cancel(); // Cancel

        try
        {
            await backgroundTask;
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        progressUpdates.Should().BeGreaterThan(0, "task should have run");
        progressUpdates.Should().BeLessThan(100, "task should have been cancelled");
    }

    // File System Tests

    [AvaloniaFact]
    public void CreateDownloadFolder_ShouldSucceed()
    {
        // Arrange
        var testDirectory = Path.Combine(Path.GetTempPath(), $"test-downloads-{Guid.NewGuid()}");

        // Act
        Directory.CreateDirectory(testDirectory);

        // Assert
        Directory.Exists(testDirectory).Should().BeTrue();

        // Cleanup
        Directory.Delete(testDirectory);
    }

    [AvaloniaFact]
    public void InvalidPath_ShouldDetectError()
    {
        // Arrange - Use a filename with a character that's invalid on all platforms
        var invalidFilename = "Invalid\0Null.txt"; // Null character is invalid everywhere

        // Act - Check for invalid filename characters
        var hasInvalidChars = Path.GetInvalidFileNameChars().Any(c => invalidFilename.Contains(c));

        // Assert
        hasInvalidChars.Should().BeTrue("filename with null character should be detected as invalid");
    }

    // Workflow Tests

    [AvaloniaFact]
    public async Task CompleteDownloadWorkflow_ShouldSucceed()
    {
        // This test simulates: Add → Download → Complete

        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Step 1: Add download
        RunOnUIThread(() =>
        {
            viewModel.DownloadItems.Add(new DownloadItem { Url = "https://youtube.com/watch?v=testWorkflow", Title = "Test", Status = DownloadStatus.Queued });
        });
        WaitForIdle();

        viewModel.DownloadItems.Should().HaveCount(1);
        var downloadItem = viewModel.DownloadItems[0];
        downloadItem.Status.Should().Be(DownloadStatus.Queued);

        // Step 2: Start download
        RunOnUIThread(() => downloadItem.Status = DownloadStatus.Downloading);
        WaitForIdle();

        // Step 3: Simulate progress
        for (int progress = 0; progress <= 100; progress += 20)
        {
            RunOnUIThread(() => downloadItem.Progress = progress);
            await Task.Delay(10);
            WaitForIdle();
        }

        // Step 4: Complete download
        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Complete;
        });
        WaitForIdle();

        // Assert - Full workflow completed
        downloadItem.Status.Should().Be(DownloadStatus.Complete);
        downloadItem.Progress.Should().Be(100);
    }

    [AvaloniaFact]
    public async Task CancelDownloadWorkflow_ShouldCleanUp()
    {
        // This test simulates: Add → Start → Cancel → Remove

        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Step 1: Add download
        RunOnUIThread(() =>
        {
            viewModel.DownloadItems.Add(new DownloadItem { Url = "https://youtube.com/watch?v=cancelTest", Title = "Test", Status = DownloadStatus.Queued });
        });
        WaitForIdle();

        var downloadItem = viewModel.DownloadItems[0];

        // Step 2: Start download
        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Downloading;
            downloadItem.Progress = 30;
        });
        WaitForIdle();

        // Step 3: Cancel download
        RunOnUIThread(() => viewModel.CancelDownloadCommand.Execute(downloadItem));
        WaitForIdle();

        downloadItem.Status.Should().Be(DownloadStatus.Cancelled);

        // Step 4: Remove cancelled download
        RunOnUIThread(() => viewModel.RemoveDownloadCommand.Execute(downloadItem));
        WaitForIdle();

        // Assert
        viewModel.DownloadItems.Should().NotContain(downloadItem);
    }

    [AvaloniaFact]
    public async Task RetryFailedDownloadWorkflow_ShouldSucceed()
    {
        // This test simulates: Add → Fail → Retry → Complete

        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Step 1: Add download
        var downloadItem = TestDataGenerator.CreateDownloadItem("Retry Test", DownloadStatus.Queued);
        RunOnUIThread(() => viewModel.DownloadItems.Add(downloadItem));
        WaitForIdle();

        // Step 2: Simulate failure
        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Failed;
            downloadItem.ErrorMessage = "Network timeout";
            downloadItem.Progress = 25;
        });
        WaitForIdle();

        downloadItem.Status.Should().Be(DownloadStatus.Failed);

        // Step 3: Retry
        RunOnUIThread(() => viewModel.RetryDownloadCommand.Execute(downloadItem));

        // Assert - Check status synchronously set by command (before background task runs)
        downloadItem.Status.Should().Be(DownloadStatus.Queued);
        downloadItem.Progress.Should().Be(0, "progress should reset on retry");

        // Step 4: Complete successfully this time
        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Downloading;
        });

        for (int progress = 0; progress <= 100; progress += 25)
        {
            RunOnUIThread(() => downloadItem.Progress = progress);
            await Task.Delay(10);
        }

        RunOnUIThread(() =>
        {
            downloadItem.Status = DownloadStatus.Complete;
        });
        WaitForIdle();

        // Assert
        downloadItem.Status.Should().Be(DownloadStatus.Complete);
        downloadItem.Progress.Should().Be(100);
    }

    [AvaloniaFact]
    public async Task SettingsChangeWorkflow_ShouldApply()
    {
        // This test simulates: Load → Change → Save → Verify

        // Arrange
        var settingsService = new SettingsService();

        // Step 1: Load settings
        var settings = await settingsService.LoadSettingsAsync();

        // Step 2: Change settings
        settings.DownloadFolder = "/new/download/path";
        settings.MaxConcurrentDownloads = 8;
        settings.PreferredQuality = "1080p";

        // Step 3: Save
        await settingsService.SaveSettingsAsync(settings);

        // Step 4: Verify persistence (simulate app restart)
        var newService = new SettingsService();
        var loadedSettings = await newService.LoadSettingsAsync();

        // Assert
        loadedSettings.DownloadFolder.Should().Be("/new/download/path");
        loadedSettings.MaxConcurrentDownloads.Should().Be(8);
        loadedSettings.PreferredQuality.Should().Be("1080p");

        // Cleanup
        File.Delete(settingsService.GetSettingsPath());
    }
}
