using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Snapshots;

/// <summary>
/// Visual regression tests for MainWindow.
/// These tests capture snapshots and compare against verified baselines.
/// </summary>
public class MainWindowSnapshotTests : VisualRegressionTestBase
{
    /// <summary>
    /// Helper method to verify a bitmap snapshot
    /// </summary>
    private static async Task VerifyBitmapAsync(Bitmap? bitmap, string fileName)
    {
        using var stream = new MemoryStream();
        bitmap!.Save(stream);
        stream.Position = 0;

        await Verify(stream, "png")
            .UseFileName(fileName);
    }

    /// <summary>
    /// Test 1: Empty state - No downloads in the list
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_EmptyState_ShouldMatchBaseline()
    {
        // Arrange - Create MainWindow with empty ViewModel
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear(); // Remove any sample data

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        // Act - Capture snapshot
        var snapshot = await CaptureWindowSnapshotAsync(
            window,
            StandardWindowSize.Width,
            StandardWindowSize.Height);

        // Assert - Compare against verified baseline
        await VerifyBitmapAsync(snapshot, "MainWindow_EmptyState");
    }

    /// <summary>
    /// Test 2: Window with 3 downloads in different states
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_WithDownloads_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        // Add test downloads in various states
        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=test1",
            Title = "Test Video 1 - Downloading",
            Status = DownloadStatus.Downloading,
            Progress = 45.5,
            DownloadSpeed = 2.5 * 1024 * 1024, // 2.5 MB/s
            AddedDate = new DateTime(2024, 1, 15)
        });

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=test2",
            Title = "Test Video 2 - Complete",
            Status = DownloadStatus.Complete,
            Progress = 100,
            CompletedDate = new DateTime(2024, 1, 14),
            AddedDate = new DateTime(2024, 1, 14)
        });

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=test3",
            Title = "Test Video 3 - Queued",
            Status = DownloadStatus.Queued,
            Progress = 0,
            AddedDate = new DateTime(2024, 1, 16)
        });

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_WithDownloads");
    }

    /// <summary>
    /// Test 3: Download with Queued status
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_DownloadStatus_Queued_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=queued",
            Title = "Queued Download Test",
            Status = DownloadStatus.Queued,
            Progress = 0,
            ProgressInfo = "Waiting in queue...",
            AddedDate = DateTime.UtcNow
        });

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_DownloadStatus_Queued");
    }

    /// <summary>
    /// Test 4: Download with Downloading status
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_DownloadStatus_Downloading_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=downloading",
            Title = "Downloading Test Video",
            Status = DownloadStatus.Downloading,
            Progress = 33.3,
            DownloadSpeed = 1.5 * 1024 * 1024, // 1.5 MB/s
            DownloadedBytes = 50 * 1024 * 1024, // 50 MB
            TotalBytes = 150 * 1024 * 1024, // 150 MB
            ProgressInfo = "Downloading...",
            AddedDate = DateTime.UtcNow
        });

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_DownloadStatus_Downloading");
    }

    /// <summary>
    /// Test 5: Download with Complete status
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_DownloadStatus_Complete_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=complete",
            Title = "Completed Download Test",
            Status = DownloadStatus.Complete,
            Progress = 100,
            TotalBytes = 200 * 1024 * 1024, // 200 MB
            CompletedDate = DateTime.UtcNow.AddMinutes(-5),
            ProgressInfo = "Complete",
            AddedDate = DateTime.UtcNow.AddMinutes(-10)
        });

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_DownloadStatus_Complete");
    }

    /// <summary>
    /// Test 6: Download with Failed status
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_DownloadStatus_Failed_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=failed",
            Title = "Failed Download Test",
            Status = DownloadStatus.Failed,
            Progress = 25.0,
            ErrorMessage = "Network connection lost",
            ProgressInfo = "Failed",
            AddedDate = DateTime.UtcNow
        });

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_DownloadStatus_Failed");
    }

    /// <summary>
    /// Test 7: Download with Cancelled status
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_DownloadStatus_Cancelled_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        viewModel.DownloadItems.Add(new DownloadItem
        {
            Url = "https://youtube.com/watch?v=cancelled",
            Title = "Cancelled Download Test",
            Status = DownloadStatus.Cancelled,
            Progress = 10.0,
            ProgressInfo = "Cancelled",
            AddedDate = DateTime.UtcNow
        });

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_DownloadStatus_Cancelled");
    }

    /// <summary>
    /// Test 8: Add download dialog open state
    /// </summary>
    [AvaloniaFact]
    public async Task MainWindow_AddDownloadDialogOpen_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.DownloadItems.Clear();

        var window = await CreateWindowWithViewModelAsync<MainWindow, MainWindowViewModel>(
            () => viewModel);

        // Act - Open the add download dialog
        RunOnUIThread(() => viewModel.ShowAddDownloadDialogCommand.Execute(null));
        WaitForIdle();

        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "MainWindow_AddDownloadDialogOpen");
    }
}
