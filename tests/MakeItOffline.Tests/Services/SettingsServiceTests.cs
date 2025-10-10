using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class SettingsServiceTests : IDisposable
{
    private readonly string _testSettingsPath;
    private readonly string _originalAppData;

    public SettingsServiceTests()
    {
        // Create a temporary directory for test settings
        var tempDir = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        
        // Override AppData location for tests
        _originalAppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _testSettingsPath = Path.Combine(tempDir, "Make-It-Offline", "settings.json");
        
        // Create the test directory structure
        Directory.CreateDirectory(Path.GetDirectoryName(_testSettingsPath)!);
    }

    public void Dispose()
    {
        // Clean up test directory
        var testDir = Path.GetDirectoryName(Path.GetDirectoryName(_testSettingsPath)!);
        if (Directory.Exists(testDir))
        {
            try
            {
                Directory.Delete(testDir, true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public async Task LoadSettingsAsync_WhenFileDoesNotExist_ShouldReturnDefaults()
    {
        // Arrange
        var service = new SettingsService();
        
        // Ensure file doesn't exist
        var settingsPath = service.GetSettingsPath();
        if (File.Exists(settingsPath))
        {
            File.Delete(settingsPath);
        }

        // Act
        var settings = await service.LoadSettingsAsync();

        // Assert
        settings.Should().NotBeNull();
        settings.MaxConcurrentDownloads.Should().Be(3);
        settings.PreferredQuality.Should().Be("best");
        settings.AutomaticallyDownloadSubtitles.Should().BeFalse();
        settings.DarkMode.Should().BeTrue();
        settings.YtDlpPath.Should().Be("yt-dlp");
        settings.FFmpegPath.Should().Be("ffmpeg");
    }

    [Fact]
    public async Task LoadSettingsAsync_WhenFileExists_ShouldLoadSettings()
    {
        // Arrange
        var service = new SettingsService();
        var expectedSettings = new AppSettings
        {
            MaxConcurrentDownloads = 5,
            PreferredQuality = "1080p",
            AutomaticallyDownloadSubtitles = true,
            DarkMode = false,
            YtDlpPath = "/custom/path/yt-dlp",
            FFmpegPath = "/custom/path/ffmpeg"
        };
        
        await service.SaveSettingsAsync(expectedSettings);

        // Act
        var loadedSettings = await service.LoadSettingsAsync();

        // Assert
        loadedSettings.Should().NotBeNull();
        loadedSettings.MaxConcurrentDownloads.Should().Be(5);
        loadedSettings.PreferredQuality.Should().Be("1080p");
        loadedSettings.AutomaticallyDownloadSubtitles.Should().BeTrue();
        loadedSettings.DarkMode.Should().BeFalse();
        loadedSettings.YtDlpPath.Should().Be("/custom/path/yt-dlp");
        loadedSettings.FFmpegPath.Should().Be("/custom/path/ffmpeg");
    }

    [Fact]
    public async Task SaveSettingsAsync_ShouldPersistSettingsToFile()
    {
        // Arrange
        var service = new SettingsService();
        var settings = new AppSettings
        {
            MaxConcurrentDownloads = 10,
            PreferredQuality = "720p",
            AutomaticallyDownloadSubtitles = true
        };

        // Act
        await service.SaveSettingsAsync(settings);

        // Assert
        var settingsPath = service.GetSettingsPath();
        File.Exists(settingsPath).Should().BeTrue();
        
        var fileContent = await File.ReadAllTextAsync(settingsPath);
        fileContent.Should().Contain("\"MaxConcurrentDownloads\": 10");
        fileContent.Should().Contain("\"PreferredQuality\": \"720p\"");
        fileContent.Should().Contain("\"AutomaticallyDownloadSubtitles\": true");
    }

    [Fact]
    public async Task SaveSettingsAsync_WhenDirectoryDoesNotExist_ShouldCreateDirectory()
    {
        // Arrange
        var service = new SettingsService();
        var settingsPath = service.GetSettingsPath();
        var directory = Path.GetDirectoryName(settingsPath)!;
        
        // Ensure directory doesn't exist
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }

        var settings = new AppSettings();

        // Act
        await service.SaveSettingsAsync(settings);

        // Assert
        Directory.Exists(directory).Should().BeTrue();
        File.Exists(settingsPath).Should().BeTrue();
    }

    [Fact]
    public async Task ResetToDefaultsAsync_ShouldSaveDefaultSettings()
    {
        // Arrange
        var service = new SettingsService();
        
        // First save custom settings
        var customSettings = new AppSettings
        {
            MaxConcurrentDownloads = 20,
            PreferredQuality = "4K",
            DarkMode = false
        };
        await service.SaveSettingsAsync(customSettings);

        // Act
        await service.ResetToDefaultsAsync();

        // Assert
        var loadedSettings = await service.LoadSettingsAsync();
        loadedSettings.MaxConcurrentDownloads.Should().Be(3);
        loadedSettings.PreferredQuality.Should().Be("best");
        loadedSettings.DarkMode.Should().BeTrue();
    }

    [Fact]
    public async Task LoadSettingsAsync_WhenFileIsCorrupted_ShouldReturnDefaults()
    {
        // Arrange
        var service = new SettingsService();
        var settingsPath = service.GetSettingsPath();
        
        // Write invalid JSON
        await File.WriteAllTextAsync(settingsPath, "{ invalid json content }");

        // Act
        var settings = await service.LoadSettingsAsync();

        // Assert
        settings.Should().NotBeNull();
        settings.MaxConcurrentDownloads.Should().Be(3); // Default value
    }

    [Fact]
    public void GetSettingsPath_ShouldReturnValidPath()
    {
        // Arrange
        var service = new SettingsService();

        // Act
        var path = service.GetSettingsPath();

        // Assert
        path.Should().NotBeNullOrEmpty();
        path.Should().EndWith("settings.json");
        path.Should().Contain("Make-It-Offline");
    }
}
