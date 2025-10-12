using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Snapshots;

/// <summary>
/// Visual regression tests for SettingsWindow.
/// These tests capture snapshots and compare against verified baselines.
/// </summary>
public class SettingsWindowSnapshotTests : VisualRegressionTestBase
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
    /// Test 1: Default settings state
    /// </summary>
    [AvaloniaFact]
    public async Task SettingsWindow_DefaultState_ShouldMatchBaseline()
    {
        // Arrange - Create SettingsWindow with default settings
        var viewModel = new MainWindowViewModel();
        // Settings already has default values from AppSettings constructor

        var window = await CreateWindowWithViewModelAsync<SettingsWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act - Capture snapshot
        var snapshot = await CaptureWindowSnapshotAsync(
            window,
            StandardWindowSize.Width,
            StandardWindowSize.Height);

        // Assert - Compare against verified baseline
        await VerifyBitmapAsync(snapshot, "SettingsWindow_DefaultState");
    }

    /// <summary>
    /// Test 2: Custom download path
    /// </summary>
    [AvaloniaFact]
    public async Task SettingsWindow_CustomDownloadPath_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.Settings.DownloadFolder = "/custom/path/to/downloads";

        var window = await CreateWindowWithViewModelAsync<SettingsWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "SettingsWindow_CustomDownloadPath");
    }

    /// <summary>
    /// Test 3: Different quality settings
    /// </summary>
    [AvaloniaFact]
    public async Task SettingsWindow_DifferentQuality_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.Settings.PreferredQuality = "720p";
        viewModel.Settings.AutomaticallyDownloadSubtitles = true;

        var window = await CreateWindowWithViewModelAsync<SettingsWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "SettingsWindow_DifferentQuality");
    }

    /// <summary>
    /// Test 4: Max concurrent downloads variations
    /// </summary>
    [AvaloniaFact]
    public async Task SettingsWindow_MaxConcurrentDownloads_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.Settings.MaxConcurrentDownloads = 10;

        var window = await CreateWindowWithViewModelAsync<SettingsWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "SettingsWindow_MaxConcurrentDownloads");
    }

    /// <summary>
    /// Test 5: All settings customized
    /// </summary>
    [AvaloniaFact]
    public async Task SettingsWindow_AllSettingsCustomized_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.Settings.DownloadFolder = "/home/user/Videos/MyDownloads";
        viewModel.Settings.MaxConcurrentDownloads = 5;
        viewModel.Settings.PreferredQuality = "1080p";
        viewModel.Settings.AutomaticallyDownloadSubtitles = true;
        viewModel.Settings.DarkMode = true;
        viewModel.Settings.YtDlpPath = "/usr/local/bin/yt-dlp";
        viewModel.Settings.FFmpegPath = "/usr/local/bin/ffmpeg";

        var window = await CreateWindowWithViewModelAsync<SettingsWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "SettingsWindow_AllSettingsCustomized");
    }

    /// <summary>
    /// Test 6: Minimal concurrent downloads
    /// </summary>
    [AvaloniaFact]
    public async Task SettingsWindow_MinimalConcurrentDownloads_ShouldMatchBaseline()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.Settings.MaxConcurrentDownloads = 1;
        viewModel.Settings.PreferredQuality = "360p";
        viewModel.Settings.AutomaticallyDownloadSubtitles = false;

        var window = await CreateWindowWithViewModelAsync<SettingsWindow, MainWindowViewModel>(
            () => viewModel);

        WaitForIdle();

        // Act
        var snapshot = await CaptureWindowSnapshotAsync(window, 1280, 720);

        // Assert
        await VerifyBitmapAsync(snapshot, "SettingsWindow_MinimalConcurrentDownloads");
    }
}
