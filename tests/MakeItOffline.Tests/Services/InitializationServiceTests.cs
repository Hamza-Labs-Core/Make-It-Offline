using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class InitializationServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public InitializationServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", "InitService", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, true);
            }
            catch
            {
                // Ignore best-effort cleanup
            }
        }
    }

    [Fact]
    public async Task InitializeAsync_WithMinimalServices_ShouldCompleteAllStepsAndUpdateSplash()
    {
        var splash = new SplashViewModel();
        var services = new ServiceCollection();
        services.AddSingleton(new SettingsService(_settingsPath));
        var provider = services.BuildServiceProvider();

        var initService = new InitializationService(splash, provider);

        await initService.InitializeAsync();

        splash.IsLoading.Should().BeFalse();
        splash.StatusMessage.Should().Be("Ready");
        splash.ProgressText.Should().Be("100%");
        splash.ProgressValue.Should().Be(splash.ProgressMaximum);
    }

    [Fact]
    public async Task InitializeAsync_WhenAutoUpdateEnabledAndUpdateSucceeds_ShouldAutoUpdateAndNotifySuccess()
    {
        var splash = new SplashViewModel();
        var settingsService = new SettingsService(_settingsPath);
        var settings = new AppSettings
        {
            MaxConcurrentDownloads = 4,
            Update = new UpdateSettings
            {
                CheckForUpdatesOnStartup = true,
                AutoUpdateYtDlp = true
            }
        };

        var mockUpdate = new Mock<IUpdateService>();
        mockUpdate.Setup(u => u.CheckYtDlpUpdateAsync()).ReturnsAsync(new UpdateCheckResult
        {
            UpdateAvailable = true,
            CurrentVersion = "2025.01.01",
            LatestVersion = "2026.11.01"
        });
        mockUpdate.Setup(u => u.UpdateYtDlpAsync(null)).ReturnsAsync(true);

        var mockNotify = new Mock<INotificationService>();
        var mockClipboard = new Mock<IClipboardMonitorService>();
        var mockQueue = new Mock<IDownloadQueueManager>();

        var services = new ServiceCollection();
        services.AddSingleton(settingsService);
        services.AddSingleton(settings);
        services.AddSingleton(mockUpdate.Object);
        services.AddSingleton(mockNotify.Object);
        services.AddSingleton(mockClipboard.Object);
        services.AddSingleton(mockQueue.Object);

        var initService = new InitializationService(splash, services.BuildServiceProvider());

        await initService.InitializeAsync();

        splash.IsLoading.Should().BeFalse();
        mockUpdate.Verify(u => u.CheckYtDlpUpdateAsync(), Times.Once);
        mockUpdate.Verify(u => u.UpdateYtDlpAsync(null), Times.Once);
        mockNotify.Verify(n => n.ShowInfo("Updating yt-dlp", It.Is<string>(s => s.Contains("2026.11.01")), It.IsAny<int>()), Times.Once);
        mockNotify.Verify(n => n.ShowSuccess("yt-dlp Updated", It.Is<string>(s => s.Contains("2026.11.01")), It.IsAny<int>()), Times.Once);
        mockClipboard.Verify(c => c.StartMonitoringAsync(), Times.Once);
        File.Exists(_settingsPath).Should().BeTrue();
    }

    [Fact]
    public async Task InitializeAsync_WhenAutoUpdateFails_ShouldNotifyWarningAndStillComplete()
    {
        var splash = new SplashViewModel();
        var settings = new AppSettings
        {
            Update = new UpdateSettings
            {
                CheckForUpdatesOnStartup = true,
                AutoUpdateYtDlp = true
            }
        };

        var mockUpdate = new Mock<IUpdateService>();
        mockUpdate.Setup(u => u.CheckYtDlpUpdateAsync()).ReturnsAsync(new UpdateCheckResult
        {
            UpdateAvailable = true,
            CurrentVersion = "2025.01.01",
            LatestVersion = "2026.11.01"
        });
        mockUpdate.Setup(u => u.UpdateYtDlpAsync(null)).ReturnsAsync(false);

        var mockNotify = new Mock<INotificationService>();

        var services = new ServiceCollection();
        services.AddSingleton(settings);
        services.AddSingleton(mockUpdate.Object);
        services.AddSingleton(mockNotify.Object);

        var initService = new InitializationService(splash, services.BuildServiceProvider());

        await initService.InitializeAsync();

        splash.IsLoading.Should().BeFalse();
        mockNotify.Verify(n => n.ShowWarning("Update Failed", It.IsAny<string>(), It.IsAny<int>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenAutoUpdateDisabledAndUpdateAvailable_ShouldShowUpdateNotificationWithWorkingCallback()
    {
        var splash = new SplashViewModel();
        var settings = new AppSettings
        {
            Update = new UpdateSettings
            {
                CheckForUpdatesOnStartup = true,
                AutoUpdateYtDlp = false
            }
        };

        var mockUpdate = new Mock<IUpdateService>();
        mockUpdate.Setup(u => u.CheckYtDlpUpdateAsync()).ReturnsAsync(new UpdateCheckResult
        {
            UpdateAvailable = true,
            CurrentVersion = "2025.01.01",
            LatestVersion = "2026.11.01"
        });
        mockUpdate.SetupSequence(u => u.UpdateYtDlpAsync(null))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        var successNotified = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var errorNotified = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        Action? capturedCallback = null;
        var mockNotify = new Mock<INotificationService>();
        mockNotify.Setup(n => n.ShowUpdate(
                "yt-dlp Update Available",
                It.IsAny<string>(),
                It.IsAny<Action>(),
                "Update Now"))
            .Callback<string, string, Action, string>((_, _, action, _) => capturedCallback = action);
        mockNotify.Setup(n => n.ShowSuccess("yt-dlp Updated", It.IsAny<string>(), It.IsAny<int>()))
            .Callback(() => successNotified.TrySetResult(true));
        mockNotify.Setup(n => n.ShowError("Update Failed", It.IsAny<string>(), It.IsAny<int>()))
            .Callback(() => errorNotified.TrySetResult(true));

        var services = new ServiceCollection();
        services.AddSingleton(settings);
        services.AddSingleton(mockUpdate.Object);
        services.AddSingleton(mockNotify.Object);

        var initService = new InitializationService(splash, services.BuildServiceProvider());

        await initService.InitializeAsync();

        capturedCallback.Should().NotBeNull();

        // Trigger callback once for success, once for failure
        capturedCallback!();
        (await Task.WhenAny(successNotified.Task, Task.Delay(TimeSpan.FromSeconds(5)))).Should().Be(successNotified.Task);

        capturedCallback!();
        (await Task.WhenAny(errorNotified.Task, Task.Delay(TimeSpan.FromSeconds(5)))).Should().Be(errorNotified.Task);

        mockNotify.Verify(n => n.ShowSuccess("yt-dlp Updated", It.IsAny<string>(), It.IsAny<int>()), Times.Once);
        mockNotify.Verify(n => n.ShowError("Update Failed", It.IsAny<string>(), It.IsAny<int>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenUpdateCheckFailsOrAlreadyUpToDate_ShouldContinueGracefully()
    {
        var splash = new SplashViewModel();
        var settings = new AppSettings
        {
            Update = new UpdateSettings { CheckForUpdatesOnStartup = true }
        };

        var mockUpdate = new Mock<IUpdateService>();
        mockUpdate.Setup(u => u.CheckYtDlpUpdateAsync()).ReturnsAsync(new UpdateCheckResult
        {
            ErrorMessage = "Network unreachable"
        });

        var mockNotify = new Mock<INotificationService>();
        var services = new ServiceCollection();
        services.AddSingleton(settings);
        services.AddSingleton(mockUpdate.Object);
        services.AddSingleton(mockNotify.Object);

        var initService = new InitializationService(splash, services.BuildServiceProvider());

        await initService.InitializeAsync();

        splash.IsLoading.Should().BeFalse();
        mockNotify.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InitializeAsync_WhenNonCriticalBackgroundServiceThrows_ShouldLogAndContinue()
    {
        var splash = new SplashViewModel();
        var mockClipboard = new Mock<IClipboardMonitorService>();
        mockClipboard.Setup(c => c.StartMonitoringAsync()).ThrowsAsync(new InvalidOperationException("Clipboard unavailable"));

        var services = new ServiceCollection();
        services.AddSingleton(mockClipboard.Object);

        var initService = new InitializationService(splash, services.BuildServiceProvider());

        await initService.InitializeAsync();

        splash.IsLoading.Should().BeFalse();
        splash.StatusMessage.Should().Be("Ready");
    }

    [Fact]
    public async Task InitializeAsync_WhenCriticalStepFails_ShouldThrowInitializationException()
    {
        var splash = new SplashViewModel();
        var mockProvider = new Mock<IServiceProvider>();
        mockProvider.Setup(p => p.GetService(typeof(SettingsService)))
            .Throws(new InvalidOperationException("Corrupted settings provider"));

        var initService = new InitializationService(splash, mockProvider.Object);

        Func<Task> act = () => initService.InitializeAsync();

        var ex = await act.Should().ThrowAsync<InitializationException>();
        ex.Which.Message.Should().Contain("Loading configuration");
        ex.Which.InnerException.Should().BeOfType<InvalidOperationException>();
    }

    [Fact]
    public void InitializationException_ShouldSupportMessageOnlyConstructor()
    {
        var ex = new InitializationException("Startup failed");

        ex.Message.Should().Be("Startup failed");
        ex.InnerException.Should().BeNull();
    }
}
