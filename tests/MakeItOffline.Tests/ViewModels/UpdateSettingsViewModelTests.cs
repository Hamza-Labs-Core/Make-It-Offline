using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels.Settings;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.ViewModels;

public class UpdateSettingsViewModelTests : IDisposable
{
    private readonly string _tempDir;
    private readonly SettingsService _settingsService;

    public UpdateSettingsViewModelTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"mio-update-vm-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _settingsService = new SettingsService(Path.Combine(_tempDir, "settings.json"));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }
        catch { }
    }

    [Fact]
    public async Task CheckForAppUpdatesCommand_WhenUpdateAvailable_ShouldExposeDownloadAndReleasePage()
    {
        var ytDlpUpdate = new Mock<IUpdateService>();
        ytDlpUpdate.Setup(s => s.GetAppVersion()).Returns("0.3.3-beta");
        ytDlpUpdate.Setup(s => s.GetInstalledYtDlpVersionAsync()).ReturnsAsync("2026.11.23");

        var appUpdate = new Mock<IAppUpdateService>();
        appUpdate.Setup(s => s.GetCurrentVersion()).Returns("0.3.3-beta");
        appUpdate.Setup(s => s.CheckForUpdatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(AppUpdateCheckResult.Available(
                currentVersion: "0.3.3-beta",
                latestVersion: "0.3.4-beta",
                tagName: "v0.3.4-beta",
                assetName: "MakeItOffline-Windows-x64.zip",
                downloadUrl: "https://example.test/MakeItOffline-Windows-x64.zip",
                checksumUrl: "https://example.test/SHA256SUMS.txt",
                expectedSha256: null,
                releasePageUrl: "https://github.com/Hamza-Labs-Core/Make-It-Offline/releases/tag/v0.3.4-beta",
                releaseNotes: "Self update",
                releaseDate: DateTime.UtcNow,
                isPrerelease: true,
                assetSizeBytes: 2048));

        var notifications = new Mock<INotificationService>();
        var logger = new Mock<ILoggerService>();

        var vm = new UpdateSettingsViewModel(
            ytDlpUpdate.Object,
            notifications.Object,
            _settingsService,
            _settingsService.Settings,
            logger.Object,
            appUpdate.Object);

        await vm.CheckForAppUpdatesCommand.ExecuteAsync(null);

        vm.AppVersion.Should().Be("0.3.3-beta");
        vm.LatestAppVersion.Should().Be("0.3.4-beta");
        vm.AppUpdateAvailable.Should().BeTrue();
        vm.AppUpdateReadyToRestart.Should().BeFalse();
        vm.HasAppReleasePageUrl.Should().BeTrue();
        vm.AppUpdateStatusMessage.Should().Contain("0.3.4-beta");
    }

    [Fact]
    public async Task DownloadAppUpdateCommand_WhenStaged_ShouldSwitchToReadyToRestart()
    {
        var ytDlpUpdate = new Mock<IUpdateService>();
        ytDlpUpdate.Setup(s => s.GetAppVersion()).Returns("0.3.3-beta");
        ytDlpUpdate.Setup(s => s.GetInstalledYtDlpVersionAsync()).ReturnsAsync("2026.11.23");

        var checkResult = AppUpdateCheckResult.Available(
            currentVersion: "0.3.3-beta",
            latestVersion: "0.3.4-beta",
            tagName: "v0.3.4-beta",
            assetName: "MakeItOffline-Windows-x64.zip",
            downloadUrl: "https://example.test/MakeItOffline-Windows-x64.zip",
            checksumUrl: null,
            expectedSha256: null,
            releasePageUrl: "https://example.test/v0.3.4-beta",
            releaseNotes: null,
            releaseDate: null,
            isPrerelease: true,
            assetSizeBytes: 1024);

        var staged = new StagedAppUpdate
        {
            Version = "0.3.4-beta",
            FromVersion = "0.3.3-beta",
            StagingDirectory = _tempDir,
            ExtractedDirectory = _tempDir,
            ExecutableName = "MakeItOffline.Avalonia.exe",
            StagedExecutablePath = Path.Combine(_tempDir, "MakeItOffline.Avalonia.exe")
        };

        var appUpdate = new Mock<IAppUpdateService>();
        appUpdate.Setup(s => s.GetCurrentVersion()).Returns("0.3.3-beta");
        appUpdate.Setup(s => s.CheckForUpdatesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(checkResult);
        appUpdate.Setup(s => s.DownloadAndStageUpdateAsync(checkResult, It.IsAny<IProgress<AppUpdateDownloadProgress>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(staged);

        var notifications = new Mock<INotificationService>();
        var logger = new Mock<ILoggerService>();

        var vm = new UpdateSettingsViewModel(
            ytDlpUpdate.Object,
            notifications.Object,
            _settingsService,
            _settingsService.Settings,
            logger.Object,
            appUpdate.Object);

        await vm.CheckForAppUpdatesCommand.ExecuteAsync(null);
        await vm.DownloadAppUpdateCommand.ExecuteAsync(null);

        vm.AppUpdateAvailable.Should().BeFalse();
        vm.AppUpdateReadyToRestart.Should().BeTrue();
        vm.AppUpdateStatusMessage.Should().Contain("0.3.4-beta").And.Contain("ready");
    }

    [Fact]
    public async Task SaveSettingsCommand_ShouldPersistAppUpdatePreferences()
    {
        var ytDlpUpdate = new Mock<IUpdateService>();
        ytDlpUpdate.Setup(s => s.GetAppVersion()).Returns("0.3.4-beta");
        ytDlpUpdate.Setup(s => s.GetInstalledYtDlpVersionAsync()).ReturnsAsync("2026.11.23");

        var appUpdate = new Mock<IAppUpdateService>();
        appUpdate.Setup(s => s.GetCurrentVersion()).Returns("0.3.4-beta");

        var vm = new UpdateSettingsViewModel(
            ytDlpUpdate.Object,
            new Mock<INotificationService>().Object,
            _settingsService,
            _settingsService.Settings,
            new Mock<ILoggerService>().Object,
            appUpdate.Object);

        vm.CheckForAppUpdatesOnStartup = false;
        vm.IncludePrereleases = false;
        await vm.SaveSettingsCommand.ExecuteAsync(null);

        var reloaded = _settingsService.LoadSettings();
        reloaded.Update.CheckForAppUpdatesOnStartup.Should().BeFalse();
        reloaded.Update.IncludePrereleases.Should().BeFalse();
    }
}
