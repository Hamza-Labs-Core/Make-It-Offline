using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Tests.Helpers;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Tests for ArchiveService - comprehensive coverage for archive management functionality
/// </summary>
public class ArchiveServiceTests : IDisposable
{
    private readonly MakeItOfflineDbContext _context;
    private readonly TestDbContextFactory _contextFactory;
    private readonly IVideoRepository _videoRepository;
    private readonly IArchiveService _archiveService;
    private readonly ILoggerService _logger;
    private readonly AppSettings _settings;
    private readonly string _testDownloadFolder;
    private readonly string _testArchiveFolder;

    public ArchiveServiceTests()
    {
        // Setup in-memory database for testing
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new MakeItOfflineDbContext(options);
        _contextFactory = new TestDbContextFactory(options);
        _videoRepository = new VideoRepository(_contextFactory);
        _logger = new TestLoggerService();

        // Create temporary test folders
        _testDownloadFolder = Path.Combine(Path.GetTempPath(), "MakeItOffline_Tests", Guid.NewGuid().ToString());
        _testArchiveFolder = Path.Combine(_testDownloadFolder, "archive");
        Directory.CreateDirectory(_testDownloadFolder);
        Directory.CreateDirectory(_testArchiveFolder);

        _settings = new AppSettings
        {
            DownloadFolder = _testDownloadFolder
        };

        _archiveService = new ArchiveService(_videoRepository, _settings, _logger);
    }

    public void Dispose()
    {
        _context?.Dispose();

        // Clean up test folders
        if (Directory.Exists(_testDownloadFolder))
        {
            try
            {
                Directory.Delete(_testDownloadFolder, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #region ArchiveVideoAsync Tests

    [Fact]
    public async Task ArchiveVideoAsync_ValidVideo_MovesFilesToArchiveAndUpdatesDatabase()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Test Video");
        var originalFilePath = video.FilePath!;
        var originalThumbnailPath = video.ThumbnailFilePath!;

        // Act
        await _archiveService.ArchiveVideoAsync(video.Id);

        // Assert
        var updatedVideo = await _videoRepository.GetByIdAsync(video.Id);
        Assert.NotNull(updatedVideo);
        Assert.True(updatedVideo.IsArchived);
        Assert.NotNull(updatedVideo.ArchivedAt);
        Assert.NotNull(updatedVideo.ArchivePath);
        Assert.True(updatedVideo.ArchivedAt <= DateTime.UtcNow);

        // Verify files moved to archive
        Assert.False(File.Exists(originalFilePath), "Original video file should be moved");
        Assert.False(File.Exists(originalThumbnailPath), "Original thumbnail should be moved");
        Assert.True(File.Exists(updatedVideo.FilePath!), "Video file should exist in archive");
        Assert.True(File.Exists(updatedVideo.ThumbnailFilePath!), "Thumbnail should exist in archive");
        Assert.Contains("archive", updatedVideo.FilePath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ArchiveVideoAsync_CustomArchivePath_MovesFilesToCustomLocation()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Custom Archive Video");
        var customArchivePath = Path.Combine(Path.GetTempPath(), "CustomArchive", Guid.NewGuid().ToString());
        Directory.CreateDirectory(customArchivePath);

        try
        {
            // Act
            await _archiveService.ArchiveVideoAsync(video.Id, customArchivePath);

            // Assert
            var updatedVideo = await _videoRepository.GetByIdAsync(video.Id);
            Assert.NotNull(updatedVideo);
            Assert.True(updatedVideo.IsArchived);
            Assert.Equal(customArchivePath, updatedVideo.ArchivePath);
            Assert.Contains(customArchivePath, updatedVideo.FilePath!);
        }
        finally
        {
            Directory.Delete(customArchivePath, recursive: true);
        }
    }

    [Fact]
    public async Task ArchiveVideoAsync_VideoNotFound_ThrowsInvalidOperationException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _archiveService.ArchiveVideoAsync(99999));
    }

    [Fact]
    public async Task ArchiveVideoAsync_AlreadyArchived_ThrowsInvalidOperationException()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Already Archived");
        await _archiveService.ArchiveVideoAsync(video.Id);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _archiveService.ArchiveVideoAsync(video.Id));
    }

    [Fact]
    public async Task ArchiveVideoAsync_NoFilePath_ThrowsInvalidOperationException()
    {
        // Arrange
        var video = new Video
        {
            Url = "https://example.com/video",
            Title = "No File Video",
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Queued,
            CreatedAt = DateTime.UtcNow,
            FilePath = null
        };
        await _videoRepository.AddAsync(video);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _archiveService.ArchiveVideoAsync(video.Id));
    }

    [Fact]
    public async Task ArchiveVideoAsync_WithSubtitles_MovesSubtitlesToArchive()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Video With Subs");
        var subtitleFile = CreateSubtitleFile(video.Id, "en", "eng");
        video.SubtitleFiles.Add(subtitleFile);
        await _videoRepository.UpdateAsync(video);

        // Act
        await _archiveService.ArchiveVideoAsync(video.Id);

        // Assert
        var updatedVideo = await _videoRepository.GetByIdAsync(video.Id);
        Assert.NotNull(updatedVideo);
        Assert.True(updatedVideo.IsArchived);

        // Verify subtitle moved
        var updatedSubtitle = updatedVideo.SubtitleFiles.First();
        Assert.Contains("archive", updatedSubtitle.FilePath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(updatedSubtitle.FilePath));
    }

    [Fact]
    public async Task ArchiveVideoAsync_WithInfoJson_MovesInfoJsonToArchive()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Video With Info");
        var infoJsonPath = Path.Combine(_testDownloadFolder, "video.info.json");
        File.WriteAllText(infoJsonPath, "{\"title\":\"Test\"}");
        video.InfoJsonPath = infoJsonPath;
        await _videoRepository.UpdateAsync(video);

        // Act
        await _archiveService.ArchiveVideoAsync(video.Id);

        // Assert
        var updatedVideo = await _videoRepository.GetByIdAsync(video.Id);
        Assert.NotNull(updatedVideo);
        Assert.True(updatedVideo.IsArchived);
        Assert.False(File.Exists(infoJsonPath), "Original info.json should be moved");
        Assert.True(File.Exists(updatedVideo.InfoJsonPath!), "Info.json should exist in archive");
        Assert.Contains("archive", updatedVideo.InfoJsonPath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ArchiveVideoAsync_FileConflict_RenamesFileWithTimestamp()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Conflict Video 1");
        var video2 = await CreateTestVideoWithFiles("Conflict Video 2");

        // Archive first video
        await _archiveService.ArchiveVideoAsync(video1.Id);

        // Create conflicting file in archive for second video
        var conflictPath = Path.Combine(_testArchiveFolder, Path.GetFileName(video2.FilePath!));
        File.Copy(video2.FilePath!, conflictPath, overwrite: true);

        // Act
        await _archiveService.ArchiveVideoAsync(video2.Id);

        // Assert
        var updatedVideo = await _videoRepository.GetByIdAsync(video2.Id);
        Assert.NotNull(updatedVideo);
        Assert.True(updatedVideo.IsArchived);
        Assert.True(File.Exists(updatedVideo.FilePath!), "Renamed file should exist");
        Assert.NotEqual(conflictPath, updatedVideo.FilePath);
    }

    #endregion

    #region UnarchiveVideoAsync Tests

    [Fact]
    public async Task UnarchiveVideoAsync_ValidArchivedVideo_RestoresFilesAndUpdatesDatabase()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Archive and Restore");
        await _archiveService.ArchiveVideoAsync(video.Id);
        var archivedFilePath = (await _videoRepository.GetByIdAsync(video.Id))!.FilePath!;

        // Act
        await _archiveService.UnarchiveVideoAsync(video.Id);

        // Assert
        var restoredVideo = await _videoRepository.GetByIdAsync(video.Id);
        Assert.NotNull(restoredVideo);
        Assert.False(restoredVideo.IsArchived);
        Assert.Null(restoredVideo.ArchivedAt);
        Assert.Null(restoredVideo.ArchivePath);

        // Verify files restored
        Assert.False(File.Exists(archivedFilePath), "Archived file should be moved back");
        Assert.True(File.Exists(restoredVideo.FilePath!), "Restored file should exist in download folder");
        Assert.DoesNotContain("archive", restoredVideo.FilePath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnarchiveVideoAsync_NotArchived_ThrowsInvalidOperationException()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Not Archived");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _archiveService.UnarchiveVideoAsync(video.Id));
    }

    [Fact]
    public async Task UnarchiveVideoAsync_VideoNotFound_ThrowsInvalidOperationException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _archiveService.UnarchiveVideoAsync(99999));
    }

    [Fact]
    public async Task UnarchiveVideoAsync_WithSubtitles_RestoresSubtitles()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Restore With Subs");
        var subtitleFile = CreateSubtitleFile(video.Id, "en", "eng");
        video.SubtitleFiles.Add(subtitleFile);
        await _videoRepository.UpdateAsync(video);
        await _archiveService.ArchiveVideoAsync(video.Id);

        // Act
        await _archiveService.UnarchiveVideoAsync(video.Id);

        // Assert
        var restoredVideo = await _videoRepository.GetByIdAsync(video.Id);
        Assert.NotNull(restoredVideo);
        Assert.False(restoredVideo.IsArchived);

        var restoredSubtitle = restoredVideo.SubtitleFiles.First();
        Assert.DoesNotContain("archive", restoredSubtitle.FilePath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(restoredSubtitle.FilePath));
    }

    #endregion

    #region GetArchivedVideosAsync Tests

    [Fact]
    public async Task GetArchivedVideosAsync_ReturnsOnlyArchivedVideos()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Archived 1");
        var video2 = await CreateTestVideoWithFiles("Archived 2");
        var video3 = await CreateTestVideoWithFiles("Not Archived");

        await _archiveService.ArchiveVideoAsync(video1.Id);
        await _archiveService.ArchiveVideoAsync(video2.Id);

        // Act
        var archivedVideos = await _archiveService.GetArchivedVideosAsync();

        // Assert
        Assert.Equal(2, archivedVideos.Count());
        Assert.All(archivedVideos, v => Assert.True(v.IsArchived));
        Assert.Contains(archivedVideos, v => v.Id == video1.Id);
        Assert.Contains(archivedVideos, v => v.Id == video2.Id);
        Assert.DoesNotContain(archivedVideos, v => v.Id == video3.Id);
    }

    [Fact]
    public async Task GetArchivedVideosAsync_NoArchivedVideos_ReturnsEmptyList()
    {
        // Arrange
        await CreateTestVideoWithFiles("Not Archived");

        // Act
        var archivedVideos = await _archiveService.GetArchivedVideosAsync();

        // Assert
        Assert.Empty(archivedVideos);
    }

    #endregion

    #region GetArchiveStatisticsAsync Tests

    [Fact]
    public async Task GetArchiveStatisticsAsync_ReturnsCorrectCountAndSize()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Archived 1", fileSize: 1000000);
        var video2 = await CreateTestVideoWithFiles("Archived 2", fileSize: 2000000);

        await _archiveService.ArchiveVideoAsync(video1.Id);
        await _archiveService.ArchiveVideoAsync(video2.Id);

        // Act
        var stats = await _archiveService.GetArchiveStatisticsAsync();

        // Assert
        Assert.Equal(2, stats.TotalCount);
        Assert.Equal(3000000, stats.TotalSizeBytes);
    }

    [Fact]
    public async Task GetArchiveStatisticsAsync_EmptyArchive_ReturnsZeros()
    {
        // Act
        var stats = await _archiveService.GetArchiveStatisticsAsync();

        // Assert
        Assert.Equal(0, stats.TotalCount);
        Assert.Equal(0, stats.TotalSizeBytes);
    }

    #endregion

    #region BulkArchiveAsync Tests

    [Fact]
    public async Task BulkArchiveAsync_ValidVideos_ArchivesAllAndReportsProgress()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Bulk 1");
        var video2 = await CreateTestVideoWithFiles("Bulk 2");
        var video3 = await CreateTestVideoWithFiles("Bulk 3");
        var videoIds = new[] { video1.Id, video2.Id, video3.Id };
        var progressReports = new List<BatchOperationProgress>();

        // Act
        var archivedCount = await _archiveService.BulkArchiveAsync(
            videoIds,
            progress: new SynchronousProgress<BatchOperationProgress>(p => progressReports.Add(p)));

        // Assert
        Assert.Equal(3, archivedCount);
        Assert.True(progressReports.Count > 0);
        Assert.Contains(progressReports, p => p.CompletedItems == 3);

        foreach (var id in videoIds)
        {
            var video = await _videoRepository.GetByIdAsync(id);
            Assert.True(video!.IsArchived);
        }
    }

    [Fact]
    public async Task BulkArchiveAsync_EmptyList_ReturnsZero()
    {
        // Act
        var archivedCount = await _archiveService.BulkArchiveAsync(new int[] { });

        // Assert
        Assert.Equal(0, archivedCount);
    }

    [Fact]
    public async Task BulkArchiveAsync_PartialFailure_ArchivesValidVideosAndContinues()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Valid 1");
        var video2 = await CreateTestVideoWithFiles("Valid 2");
        var invalidId = 99999;
        var videoIds = new[] { video1.Id, invalidId, video2.Id };

        // Act
        var archivedCount = await _archiveService.BulkArchiveAsync(videoIds);

        // Assert
        Assert.Equal(2, archivedCount);
        Assert.True((await _videoRepository.GetByIdAsync(video1.Id))!.IsArchived);
        Assert.True((await _videoRepository.GetByIdAsync(video2.Id))!.IsArchived);
    }

    [Fact]
    public async Task BulkArchiveAsync_WithCustomArchivePath_ArchivesToCustomLocation()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Custom Bulk 1");
        var video2 = await CreateTestVideoWithFiles("Custom Bulk 2");
        var customArchivePath = Path.Combine(Path.GetTempPath(), "BulkArchive", Guid.NewGuid().ToString());
        Directory.CreateDirectory(customArchivePath);

        try
        {
            // Act
            var archivedCount = await _archiveService.BulkArchiveAsync(
                new[] { video1.Id, video2.Id },
                customArchivePath);

            // Assert
            Assert.Equal(2, archivedCount);
            var updatedVideo1 = await _videoRepository.GetByIdAsync(video1.Id);
            var updatedVideo2 = await _videoRepository.GetByIdAsync(video2.Id);
            Assert.Equal(customArchivePath, updatedVideo1!.ArchivePath);
            Assert.Equal(customArchivePath, updatedVideo2!.ArchivePath);
        }
        finally
        {
            Directory.Delete(customArchivePath, recursive: true);
        }
    }

    #endregion

    #region BulkUnarchiveAsync Tests

    [Fact]
    public async Task BulkUnarchiveAsync_ValidVideos_UnarchivesAllAndReportsProgress()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Bulk Unarchive 1");
        var video2 = await CreateTestVideoWithFiles("Bulk Unarchive 2");
        var video3 = await CreateTestVideoWithFiles("Bulk Unarchive 3");
        var videoIds = new[] { video1.Id, video2.Id, video3.Id };

        foreach (var id in videoIds)
        {
            await _archiveService.ArchiveVideoAsync(id);
        }

        var progressReports = new List<BatchOperationProgress>();

        // Act
        var unarchivedCount = await _archiveService.BulkUnarchiveAsync(
            videoIds,
            progress: new SynchronousProgress<BatchOperationProgress>(p => progressReports.Add(p)));

        // Assert
        Assert.Equal(3, unarchivedCount);
        Assert.True(progressReports.Count > 0);

        foreach (var id in videoIds)
        {
            var video = await _videoRepository.GetByIdAsync(id);
            Assert.False(video!.IsArchived);
        }
    }

    [Fact]
    public async Task BulkUnarchiveAsync_EmptyList_ReturnsZero()
    {
        // Act
        var unarchivedCount = await _archiveService.BulkUnarchiveAsync(new int[] { });

        // Assert
        Assert.Equal(0, unarchivedCount);
    }

    #endregion

    #region SetArchiveFolderAsync Tests

    [Fact]
    public async Task SetArchiveFolderAsync_ValidPath_UpdatesArchiveFolder()
    {
        // Arrange
        var newArchivePath = Path.Combine(Path.GetTempPath(), "NewArchive", Guid.NewGuid().ToString());
        Directory.CreateDirectory(newArchivePath);

        try
        {
            // Act
            await _archiveService.SetArchiveFolderAsync(newArchivePath);

            // Archive a video to verify new path is used
            var video = await CreateTestVideoWithFiles("New Archive Folder");
            await _archiveService.ArchiveVideoAsync(video.Id);

            // Assert
            var archivedVideo = await _videoRepository.GetByIdAsync(video.Id);
            Assert.Contains(newArchivePath, archivedVideo!.FilePath!);
        }
        finally
        {
            Directory.Delete(newArchivePath, recursive: true);
        }
    }

    [Fact]
    public async Task SetArchiveFolderAsync_NullOrEmpty_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _archiveService.SetArchiveFolderAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _archiveService.SetArchiveFolderAsync(""));
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _archiveService.SetArchiveFolderAsync("   "));
    }

    [Fact]
    public async Task SetArchiveFolderAsync_CreatesDirectoryIfNotExists()
    {
        // Arrange
        var newArchivePath = Path.Combine(Path.GetTempPath(), "AutoCreateArchive", Guid.NewGuid().ToString());

        try
        {
            Assert.False(Directory.Exists(newArchivePath));

            // Act
            await _archiveService.SetArchiveFolderAsync(newArchivePath);

            // Assert
            Assert.True(Directory.Exists(newArchivePath));
        }
        finally
        {
            if (Directory.Exists(newArchivePath))
            {
                Directory.Delete(newArchivePath, recursive: true);
            }
        }
    }

    #endregion

    #region VerifyArchiveIntegrityAsync Tests

    [Fact]
    public async Task VerifyArchiveIntegrityAsync_AllFilesExist_ReturnsSuccess()
    {
        // Arrange
        var video1 = await CreateTestVideoWithFiles("Integrity 1");
        var video2 = await CreateTestVideoWithFiles("Integrity 2");
        await _archiveService.ArchiveVideoAsync(video1.Id);
        await _archiveService.ArchiveVideoAsync(video2.Id);

        // Act
        var result = await _archiveService.VerifyArchiveIntegrityAsync();

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.MissingFiles);
        Assert.Equal(2, result.TotalVideosChecked);
    }

    [Fact]
    public async Task VerifyArchiveIntegrityAsync_MissingFiles_ReportsMissingFiles()
    {
        // Arrange
        var video = await CreateTestVideoWithFiles("Missing File");
        await _archiveService.ArchiveVideoAsync(video.Id);

        var archivedVideo = await _videoRepository.GetByIdAsync(video.Id);
        File.Delete(archivedVideo!.FilePath!); // Delete the archived file

        // Act
        var result = await _archiveService.VerifyArchiveIntegrityAsync();

        // Assert
        Assert.False(result.IsValid);
        Assert.Single(result.MissingFiles);
        Assert.Contains(result.MissingFiles, mf => mf.VideoId == video.Id);
    }

    [Fact]
    public async Task VerifyArchiveIntegrityAsync_NoArchivedVideos_ReturnsValidResult()
    {
        // Act
        var result = await _archiveService.VerifyArchiveIntegrityAsync();

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.MissingFiles);
        Assert.Equal(0, result.TotalVideosChecked);
    }

    #endregion

    #region Helper Methods

    private async Task<Video> CreateTestVideoWithFiles(string title, long fileSize = 500000)
    {
        var videoFileName = $"{Guid.NewGuid()}.mp4";
        var videoFilePath = Path.Combine(_testDownloadFolder, videoFileName);
        var thumbnailFileName = $"{Guid.NewGuid()}.jpg";
        var thumbnailFilePath = Path.Combine(_testDownloadFolder, thumbnailFileName);

        // Create dummy files
        File.WriteAllText(videoFilePath, new string('x', (int)fileSize));
        File.WriteAllText(thumbnailFilePath, "thumbnail");

        var video = new Video
        {
            Url = $"https://example.com/{Guid.NewGuid()}",
            Title = title,
            FilePath = videoFilePath,
            ThumbnailFilePath = thumbnailFilePath,
            FileSizeBytes = fileSize,
            Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Complete,
            CreatedAt = DateTime.UtcNow,
            DownloadedAt = DateTime.UtcNow
        };

        return await _videoRepository.AddAsync(video);
    }

    private SubtitleFile CreateSubtitleFile(int videoId, string languageCode, string languageName)
    {
        var subtitleFileName = $"{Guid.NewGuid()}.{languageCode}.srt";
        var subtitleFilePath = Path.Combine(_testDownloadFolder, subtitleFileName);
        File.WriteAllText(subtitleFilePath, "1\n00:00:00,000 --> 00:00:01,000\nTest subtitle");

        return new SubtitleFile
        {
            VideoId = videoId,
            LanguageCode = languageCode,
            LanguageName = languageName,
            FilePath = subtitleFilePath,
            Format = "srt",
            IsAutoGenerated = false,
            DownloadedAt = DateTime.UtcNow
        };
    }

    #endregion

    #region Test Logger Implementation

    private class TestLoggerService : ILoggerService
    {
        public void LogInformation(string message, params object[] args) { }
        public void LogWarning(string message, params object[] args) { }
        public void LogError(Exception ex, string message, params object[] args) { }
        public void LogError(string message, params object[] args) { }
        public void LogDebug(string message, params object[] args) { }
        public void LogVerbose(string message, params object[] args) { }
        public void LogFatal(Exception ex, string message, params object[] args) { }
        public void LogPerformance(string operation, TimeSpan duration, object? additionalData = null) { }
        public void LogWithContext(string message, object context, params object[] args) { }
    }

    #endregion
}
