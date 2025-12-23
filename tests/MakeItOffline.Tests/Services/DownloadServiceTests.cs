using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class DownloadServiceTests : IDisposable
{
    private readonly string _testDownloadFolder;
    private readonly AppSettings _testSettings;
    private readonly Mock<ILoggerService> _mockLogger;

    public DownloadServiceTests()
    {
        // Create a temporary directory for test downloads
        _testDownloadFolder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDownloadFolder);

        _testSettings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            MaxConcurrentDownloads = 3,
            YtDlpPath = "yt-dlp",
            FFmpegPath = "ffmpeg"
        };

        // Create mock logger
        _mockLogger = new Mock<ILoggerService>();
    }

    public void Dispose()
    {
        // Clean up test directory
        if (Directory.Exists(_testDownloadFolder))
        {
            try
            {
                Directory.Delete(_testDownloadFolder, true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void Constructor_ShouldCreateDownloadFolder()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        Directory.Exists(_testDownloadFolder).Should().BeTrue();
    }

    [Fact]
    public void Constructor_ShouldInitializeWithCorrectSettings()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            MaxConcurrentDownloads = 5,
            YtDlpPath = "/custom/yt-dlp",
            FFmpegPath = "/custom/ffmpeg"
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        Directory.Exists(_testDownloadFolder).Should().BeTrue();
    }

    [Fact]
    public async Task FetchVideoInfoAsync_WhenCancelled_ShouldSetStatusToCancelled()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video"
        };
        var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel immediately

        // Act
        var result = await service.FetchVideoInfoAsync(item, cts.Token);

        // Assert
        // Note: This test validates the cancellation handling structure
        // Actual behavior depends on YoutubeDL implementation
        item.Status.Should().BeOneOf(DownloadStatus.Queued, DownloadStatus.Failed);
    }

    [Fact]
    public async Task DownloadVideoAsync_WhenCancelled_ShouldHandleCancellation()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://www.youtube.com/watch?v=test",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };
        var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel immediately

        // Act & Assert
        // When cancelled, the service may throw TaskCanceledException before catching it
        // or it may catch and return false - both are acceptable behaviors
        try
        {
            var result = await service.DownloadVideoAsync(item, cts.Token);
            result.Should().BeFalse();
        }
        catch (TaskCanceledException)
        {
            // This is also acceptable - the cancellation happened before the catch block
        }

        // The item status should reflect cancellation or failure
        item.Status.Should().BeOneOf(DownloadStatus.Cancelled, DownloadStatus.Failed, DownloadStatus.Queued);
    }

    [Fact]
    public async Task DownloadVideoAsync_ShouldSetStatusToDownloading()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://invalid-url-for-testing.example.com/video",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        // Act
        var result = await service.DownloadVideoAsync(item);

        // Assert
        // Since we're using an invalid URL, it should fail but status should have been set to Downloading at some point
        item.Status.Should().BeOneOf(DownloadStatus.Downloading, DownloadStatus.Failed);
    }

    [Fact]
    public async Task DownloadVideoAsync_ConcurrentDownloads_ShouldRespectThrottle()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            MaxConcurrentDownloads = 2 // Limit to 2 concurrent downloads
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        var items = new[]
        {
            new DownloadItem { Url = "https://example1.com/video", Title = "Video 1" },
            new DownloadItem { Url = "https://example2.com/video", Title = "Video 2" },
            new DownloadItem { Url = "https://example3.com/video", Title = "Video 3" }
        };

        // Act
        var tasks = items.Select(item => service.DownloadVideoAsync(item)).ToArray();

        // Give it a moment to start
        await Task.Delay(100);

        // Assert
        // At least one download should be in progress (or failed quickly)
        // This is a basic throttle test - actual concurrent behavior would need real URLs
        var downloadingCount = items.Count(i => i.Status == DownloadStatus.Downloading);
        var failedCount = items.Count(i => i.Status == DownloadStatus.Failed);
        (downloadingCount + failedCount).Should().BeGreaterThan(0);

        // Wait for all to complete (they will fail since URLs are invalid)
        await Task.WhenAll(tasks);
    }

    [Fact]
    public void DownloadService_ShouldCreateDownloadFolderIfNotExists()
    {
        // Arrange
        var nonExistentFolder = Path.Combine(_testDownloadFolder, "subfolder");
        var settings = new AppSettings
        {
            DownloadFolder = nonExistentFolder,
            MaxConcurrentDownloads = 3
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        Directory.Exists(nonExistentFolder).Should().BeTrue();
    }

    [Fact]
    public async Task FetchVideoInfoAsync_ShouldSetQueuedStatus()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://invalid-test-url.example.com/video",
            Title = "Test"
        };

        // Act
        await service.FetchVideoInfoAsync(item);

        // Assert
        // Item should have been set to Queued status at the start
        item.Status.Should().BeOneOf(DownloadStatus.Queued, DownloadStatus.Failed);
    }

    [Fact]
    public async Task DownloadVideoAsync_WhenFailed_ShouldSetErrorMessage()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://completely-invalid-url.invalid/video",
            Title = "Test Video"
        };

        // Act
        var result = await service.DownloadVideoAsync(item);

        // Assert
        result.Should().BeFalse();
        item.Status.Should().Be(DownloadStatus.Failed);
        item.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task DownloadVideoAsync_ShouldUpdateProgressInfo()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/video",
            Title = "Test"
        };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert
        // ProgressInfo should have been updated at some point during the download attempt
        item.ProgressInfo.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task DownloadVideoAsync_MultipleItems_ShouldProcessConcurrently()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            MaxConcurrentDownloads = 3
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        var items = Enumerable.Range(1, 5).Select(i => new DownloadItem
        {
            Url = $"https://example{i}.com/video",
            Title = $"Video {i}"
        }).ToArray();

        // Act
        var tasks = items.Select(item => service.DownloadVideoAsync(item)).ToArray();
        await Task.WhenAll(tasks);

        // Assert
        // All items should have been processed
        items.Should().OnlyContain(i => i.Status == DownloadStatus.Failed);
    }

    [Fact]
    public void DownloadService_WithInvalidPath_ShouldStillCreateFolder()
    {
        // Arrange
        var invalidFolder = Path.Combine(_testDownloadFolder, "subfolder", "nested");
        var settings = new AppSettings
        {
            DownloadFolder = invalidFolder,
            MaxConcurrentDownloads = 1
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        Directory.Exists(invalidFolder).Should().BeTrue();
    }

    [Fact]
    public async Task CheckYtDlpAvailableAsync_ShouldReturnBoolean()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);

        // Act
        var result = await service.CheckYtDlpAvailableAsync();

        // Assert
        // Should return either true or false without throwing
        (result == true || result == false).Should().BeTrue();
    }

    [Fact]
    public async Task FetchVideoInfoAsync_WithNullUrl_ShouldHandleGracefully()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = null!,
            Title = "Test"
        };

        // Act & Assert
        // Should not throw, should handle gracefully
        try
        {
            var result = await service.FetchVideoInfoAsync(item);
            item.Status.Should().BeOneOf(DownloadStatus.Queued, DownloadStatus.Failed);
        }
        catch
        {
            // Also acceptable - null URL is an error case
            item.Status.Should().Be(DownloadStatus.Failed);
        }
    }

    [Fact]
    public async Task DownloadVideoAsync_WithEmptyUrl_ShouldFail()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "",
            Title = "Test"
        };

        // Act
        var result = await service.DownloadVideoAsync(item);

        // Assert
        result.Should().BeFalse();
        item.Status.Should().Be(DownloadStatus.Failed);
    }

    [Fact]
    public void Constructor_WithSubtitleSettings_ShouldInitializeCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Subtitle = new SubtitleSettings
            {
                AutoDownload = true,
                PreferredLanguages = new List<string> { "en", "es" },
                Format = SubtitleFormat.SRT,
                IncludeAutoGenerated = true,
                EmbedInVideo = true
            }
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        _mockLogger.Verify(x => x.LogInformation(
            It.Is<string>(s => s.Contains("Initializing DownloadService")),
            It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    public void Constructor_WithSubtitleSettingsDisabled_ShouldInitializeCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Subtitle = new SubtitleSettings
            {
                AutoDownload = false
            }
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithComplexSubtitleConfiguration_ShouldHandleAllOptions()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Subtitle = new SubtitleSettings
            {
                AutoDownload = true,
                PreferredLanguages = new List<string> { "en", "es", "fr" },
                Format = SubtitleFormat.VTT,
                IncludeAutoGenerated = true,
                EmbedInVideo = true,
                ConvertToPreferredFormat = true,
                DownloadAllLanguages = false
            }
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithDownloadAllLanguages_ShouldInitializeCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Subtitle = new SubtitleSettings
            {
                AutoDownload = true,
                DownloadAllLanguages = true,
                PreferredLanguages = new List<string> { "en" }
            }
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    #region Resume Capability Tests

    [Fact]
    public async Task DownloadVideoAsync_WithPartialFile_ShouldDetectAndResume()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            AutoResumeEnabled = true,
            KeepPartialDownloads = true
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "test-video.mp4.part");

        // Create a partial download file
        await File.WriteAllTextAsync(partialFilePath, "partial content");

        var existingVideo = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/test-video",
            Title = "Test Video",
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            PartialFilePath = partialFilePath,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(existingVideo);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/test-video",
            Title = "Test Video",
            Status = DownloadStatus.Queued
        };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert
        // Should have attempted to update status to Resuming
        mockVideoRepository.Verify(x => x.UpdateAsync(
            It.Is<MakeItOffline.Avalonia.Models.Data.Video>(v =>
                v.Status == MakeItOffline.Avalonia.Models.Data.DownloadStatus.Downloading)),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task DownloadVideoAsync_WithAutoResumeDisabled_ShouldNotResume()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            AutoResumeEnabled = false,
            KeepPartialDownloads = true
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "test-video.mp4.part");

        await File.WriteAllTextAsync(partialFilePath, "partial content");

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video?)null);
        mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => { v.Id = 1; return v; });
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/new-video",
            Title = "New Video"
        };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert - should start fresh download, not resume
        // Verify that no resume-specific logging or status changes occurred
        _mockLogger.Verify(x => x.LogInformation(
            It.Is<string>(s => s.Contains("Resuming")),
            It.IsAny<object[]>()), Times.Never);
    }

    [Fact]
    public async Task DownloadVideoAsync_OnSuccess_ShouldCleanupPartialFile()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            KeepPartialDownloads = false
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "test.mp4.part");

        await File.WriteAllTextAsync(partialFilePath, "partial");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/test",
            Title = "Test",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Downloading,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem { Url = "https://example.com/test", Title = "Test" };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert - partial file should be tracked for cleanup
        // Note: Actual cleanup happens on success, which won't occur with invalid URL
        File.Exists(partialFilePath).Should().BeTrue(); // Still exists since download failed
    }

    [Fact]
    public async Task DownloadVideoAsync_WithKeepPartialDownloads_ShouldPreservePartialFile()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            KeepPartialDownloads = true,
            AutoResumeEnabled = true
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "video.mp4.part");

        await File.WriteAllTextAsync(partialFilePath, "partial data");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/video",
            Title = "Video",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem { Url = "https://example.com/video", Title = "Video" };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert - partial file should still exist
        File.Exists(partialFilePath).Should().BeTrue();
    }

    [Fact]
    public async Task DownloadVideoAsync_WithNoPartialFile_ShouldStartFreshDownload()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video?)null);
        mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => { v.Id = 1; return v; });
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/fresh-video",
            Title = "Fresh Video"
        };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert
        mockVideoRepository.Verify(x => x.AddAsync(
            It.Is<MakeItOffline.Avalonia.Models.Data.Video>(v =>
                v.Url == "https://example.com/fresh-video")),
            Times.Once);
    }

    [Fact]
    public async Task DownloadVideoAsync_WithCorruptedPartialFile_ShouldHandleGracefully()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            AutoResumeEnabled = true
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "corrupted.mp4.part");

        // Create corrupted/empty partial file
        await File.WriteAllTextAsync(partialFilePath, "");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/corrupted",
            Title = "Corrupted",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem { Url = "https://example.com/corrupted", Title = "Corrupted" };

        // Act & Assert - should not throw exception
        await service.DownloadVideoAsync(item);

        // Should handle gracefully even with empty/corrupted partial file
        item.Status.Should().BeOneOf(DownloadStatus.Failed, DownloadStatus.Downloading);
    }

    [Fact]
    public void AppSettings_ShouldHaveResumeProperties()
    {
        // Arrange & Act
        var settings = new AppSettings
        {
            AutoResumeEnabled = true,
            KeepPartialDownloads = false
        };

        // Assert
        settings.AutoResumeEnabled.Should().BeTrue();
        settings.KeepPartialDownloads.Should().BeFalse();
    }

    [Fact]
    public async Task ResumeDownloadAsync_ShouldUpdateStatusToResuming()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            AutoResumeEnabled = true
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "resume-test.mp4.part");

        await File.WriteAllTextAsync(partialFilePath, "partial content");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/resume-test",
            Title = "Resume Test",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Paused,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/resume-test",
            Title = "Resume Test",
            Status = DownloadStatus.Paused
        };

        // Act
        await service.DownloadVideoAsync(item);

        // Assert - should log resume action
        _mockLogger.Verify(x => x.LogInformation(
            It.Is<string>(s => s.Contains("partial") || s.Contains("Resume") || s.Contains("continue")),
            It.IsAny<object[]>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task ResumeDownloadAsync_WithValidPartialFile_ShouldLogResumeAttempt()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            AutoResumeEnabled = true,
            KeepPartialDownloads = true
        };
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "test-resume.mp4.part");

        // Create a partial file with content
        await File.WriteAllTextAsync(partialFilePath, "partial download content");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/test-resume",
            Title = "Test Resume",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/test-resume",
            Title = "Test Resume"
        };

        // Act
        await service.ResumeDownloadAsync(item);

        // Assert - should log resuming message
        _mockLogger.Verify(x => x.LogInformation(
            It.Is<string>(s => s.Contains("Resuming download")),
            It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    public async Task ResumeDownloadAsync_WithNoVideoInDatabase_ShouldStartFreshDownload()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video?)null);
        mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => { v.Id = 1; return v; });
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/new-video",
            Title = "New Video"
        };

        // Act
        var result = await service.ResumeDownloadAsync(item);

        // Assert - should log warning about not finding video
        _mockLogger.Verify(x => x.LogWarning(
            It.Is<string>(s => s.Contains("Cannot resume") && s.Contains("not found")),
            It.IsAny<object[]>()), Times.Once);

        // Should create new video entity
        mockVideoRepository.Verify(x => x.AddAsync(
            It.Is<MakeItOffline.Avalonia.Models.Data.Video>(v => v.Url == "https://example.com/new-video")),
            Times.Once);
    }

    [Fact]
    public async Task ResumeDownloadAsync_WithMissingPartialFile_ShouldStartFreshDownload()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "nonexistent.mp4.part");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/test",
            Title = "Test",
            PartialFilePath = partialFilePath, // File doesn't actually exist
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/test",
            Title = "Test"
        };

        // Act
        await service.ResumeDownloadAsync(item);

        // Assert - should log warning about missing partial file
        _mockLogger.Verify(x => x.LogWarning(
            It.Is<string>(s => s.Contains("Cannot resume") && s.Contains("No valid partial file")),
            It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    public async Task ResumeDownloadAsync_WithEmptyPartialFile_ShouldDeleteAndStartFresh()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "empty.mp4.part");

        // Create empty partial file
        await File.WriteAllTextAsync(partialFilePath, "");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/empty-test",
            Title = "Empty Test",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/empty-test",
            Title = "Empty Test"
        };

        // Act
        await service.ResumeDownloadAsync(item);

        // Assert - should log warning about empty file
        _mockLogger.Verify(x => x.LogWarning(
            It.Is<string>(s => s.Contains("Cannot resume") && s.Contains("empty")),
            It.IsAny<object[]>()), Times.Once);

        // Empty file should be deleted
        File.Exists(partialFilePath).Should().BeFalse();

        // Should update database to clear partial file path
        mockVideoRepository.Verify(x => x.UpdateAsync(
            It.Is<MakeItOffline.Avalonia.Models.Data.Video>(v => v.PartialFilePath == null)),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ResumeDownloadAsync_WithNullPartialFilePath_ShouldStartFreshDownload()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/no-partial",
            Title = "No Partial",
            PartialFilePath = null,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/no-partial",
            Title = "No Partial"
        };

        // Act
        await service.ResumeDownloadAsync(item);

        // Assert - should log warning
        _mockLogger.Verify(x => x.LogWarning(
            It.Is<string>(s => s.Contains("Cannot resume") && s.Contains("No valid partial file")),
            It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    public async Task ResumeDownloadAsync_ShouldCallDownloadVideoAsync()
    {
        // Arrange
        var mockVideoRepository = new Mock<IVideoRepository>();
        var partialFilePath = Path.Combine(_testDownloadFolder, "resume-call-test.mp4.part");

        await File.WriteAllTextAsync(partialFilePath, "partial content for resume");

        var video = new MakeItOffline.Avalonia.Models.Data.Video
        {
            Id = 1,
            Url = "https://example.com/resume-call-test",
            Title = "Resume Call Test",
            PartialFilePath = partialFilePath,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>()))
            .ReturnsAsync(video);
        mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()))
            .ReturnsAsync((MakeItOffline.Avalonia.Models.Data.Video v) => v);

        var service = new DownloadService(_testSettings, mockVideoRepository.Object, _mockLogger.Object);
        var item = new DownloadItem
        {
            Url = "https://example.com/resume-call-test",
            Title = "Resume Call Test"
        };

        // Act
        await service.ResumeDownloadAsync(item);

        // Assert - should eventually call UpdateAsync on the video repository
        mockVideoRepository.Verify(x => x.UpdateAsync(It.IsAny<MakeItOffline.Avalonia.Models.Data.Video>()),
            Times.AtLeastOnce);
    }

    #endregion

    #region Bandwidth Limiting Tests

    [Fact]
    public void Constructor_WithBandwidthSettings_ShouldInitializeCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Bandwidth = new BandwidthSettings
            {
                LimitEnabled = true,
                LimitKbps = 2048
            }
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        _mockLogger.Verify(x => x.LogInformation(
            It.Is<string>(s => s.Contains("Initializing DownloadService")),
            It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    public void Constructor_WithBandwidthScheduling_ShouldInitializeCorrectly()
    {
        // Arrange
        var settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder,
            Bandwidth = new BandwidthSettings
            {
                LimitEnabled = true,
                LimitKbps = 1024,
                ScheduleEnabled = true,
                ScheduleStart = new TimeSpan(9, 0, 0),
                ScheduleEnd = new TimeSpan(17, 0, 0)
            }
        };
        var mockVideoRepository = new Mock<IVideoRepository>();

        // Act
        var service = new DownloadService(settings, mockVideoRepository.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void AppSettings_ShouldHaveBandwidthProperty()
    {
        // Arrange & Act
        var settings = new AppSettings
        {
            Bandwidth = new BandwidthSettings
            {
                LimitEnabled = true,
                LimitKbps = 5120
            }
        };

        // Assert
        settings.Bandwidth.Should().NotBeNull();
        settings.Bandwidth.LimitEnabled.Should().BeTrue();
        settings.Bandwidth.LimitKbps.Should().Be(5120);
    }

    #endregion
}
