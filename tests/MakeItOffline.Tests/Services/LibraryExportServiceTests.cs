using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Unit tests for LibraryExportService
/// Tests export and import functionality with various merge strategies
/// </summary>
public class LibraryExportServiceTests : IDisposable
{
    private readonly Mock<IVideoRepository> _mockVideoRepository;
    private readonly Mock<IChannelRepository> _mockChannelRepository;
    private readonly Mock<IPlaylistRepository> _mockPlaylistRepository;
    private readonly Mock<ITagRepository> _mockTagRepository;
    private readonly Mock<ICollectionRepository> _mockCollectionRepository;
    private readonly Mock<IProfileRepository> _mockProfileRepository;
    private readonly Mock<ILoggerService> _mockLogger;
    private readonly AppSettings _testSettings;
    private readonly string _testExportFolder;
    private readonly LibraryExportService _service;

    public LibraryExportServiceTests()
    {
        // Create mocks
        _mockVideoRepository = new Mock<IVideoRepository>();
        _mockChannelRepository = new Mock<IChannelRepository>();
        _mockPlaylistRepository = new Mock<IPlaylistRepository>();
        _mockTagRepository = new Mock<ITagRepository>();
        _mockCollectionRepository = new Mock<ICollectionRepository>();
        _mockProfileRepository = new Mock<IProfileRepository>();
        _mockLogger = new Mock<ILoggerService>();

        // Create test settings
        _testSettings = new AppSettings
        {
            DownloadFolder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests"),
            MaxConcurrentDownloads = 3
        };

        // Create test export folder
        _testExportFolder = Path.Combine(Path.GetTempPath(), "MakeItOfflineExportTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testExportFolder);

        // Create service instance
        _service = new LibraryExportService(
            _mockVideoRepository.Object,
            _mockChannelRepository.Object,
            _mockPlaylistRepository.Object,
            _mockTagRepository.Object,
            _mockCollectionRepository.Object,
            _mockProfileRepository.Object,
            _testSettings,
            _mockLogger.Object);
    }

    public void Dispose()
    {
        // Clean up test directory
        if (Directory.Exists(_testExportFolder))
        {
            try
            {
                Directory.Delete(_testExportFolder, true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    #region Export Tests

    [Fact]
    public async Task ExportLibraryAsync_WithEmptyLibrary_ShouldCreateValidExportFile()
    {
        // Arrange
        SetupEmptyRepositories();
        var exportPath = Path.Combine(_testExportFolder, "empty_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath);

        // Assert
        result.Should().BeTrue();
        File.Exists(exportPath).Should().BeTrue();

        var json = await File.ReadAllTextAsync(exportPath);
        var export = JsonSerializer.Deserialize<LibraryExport>(json);

        export.Should().NotBeNull();
        export!.Metadata.Should().NotBeNull();
        export.Metadata.Version.Should().Be(LibraryExportService.CurrentVersion);
        export.Videos.Should().BeEmpty();
        export.Channels.Should().BeEmpty();
        export.Playlists.Should().BeEmpty();
        export.Tags.Should().BeEmpty();
        export.Collections.Should().BeEmpty();
    }

    [Fact]
    public async Task ExportLibraryAsync_WithVideos_ShouldExportAllVideos()
    {
        // Arrange
        var testVideos = CreateTestVideos(5);
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testVideos);
        SetupOtherEmptyRepositories();

        var exportPath = Path.Combine(_testExportFolder, "videos_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath);

        // Assert
        result.Should().BeTrue();
        File.Exists(exportPath).Should().BeTrue();

        var json = await File.ReadAllTextAsync(exportPath);
        var export = JsonSerializer.Deserialize<LibraryExport>(json);

        export.Should().NotBeNull();
        export!.Videos.Should().HaveCount(5);
        export.Metadata.VideoCount.Should().Be(5);

        // Verify video data is correctly exported
        export.Videos[0].Title.Should().Be("Test Video 1");
        export.Videos[0].Url.Should().Be("https://youtube.com/watch?v=test1");
    }

    [Fact]
    public async Task ExportLibraryAsync_WithChannels_ShouldExportAllChannels()
    {
        // Arrange
        var testChannels = CreateTestChannels(3);
        SetupOtherEmptyRepositories();
        _mockChannelRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testChannels);
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Video>());

        var exportPath = Path.Combine(_testExportFolder, "channels_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath);

        // Assert
        result.Should().BeTrue();
        var export = await DeserializeExport(exportPath);

        export.Channels.Should().HaveCount(3);
        export.Metadata.ChannelCount.Should().Be(3);
        export.Channels[0].Name.Should().Be("Test Channel 1");
    }

    [Fact]
    public async Task ExportLibraryAsync_WithPlaylists_ShouldExportPlaylistsWithVideoReferences()
    {
        // Arrange
        var testVideos = CreateTestVideos(3);
        var testPlaylists = CreateTestPlaylistsWithVideos(2, testVideos);

        SetupOtherEmptyRepositories();
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testVideos);
        _mockPlaylistRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testPlaylists);
        _mockChannelRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Channel>());

        var exportPath = Path.Combine(_testExportFolder, "playlists_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath);

        // Assert
        result.Should().BeTrue();
        var export = await DeserializeExport(exportPath);

        export.Playlists.Should().HaveCount(2);
        export.Playlists[0].VideoUrls.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ExportLibraryAsync_WithTags_ShouldExportAllTags()
    {
        // Arrange
        var testTags = CreateTestTags(4);
        SetupOtherEmptyRepositories();
        _mockTagRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testTags);
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Video>());

        var exportPath = Path.Combine(_testExportFolder, "tags_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath);

        // Assert
        result.Should().BeTrue();
        var export = await DeserializeExport(exportPath);

        export.Tags.Should().HaveCount(4);
        export.Metadata.TagCount.Should().Be(4);
    }

    [Fact]
    public async Task ExportLibraryAsync_WithCollections_ShouldExportCollectionsWithVideoReferences()
    {
        // Arrange
        var testVideos = CreateTestVideos(5);
        var testCollections = CreateTestCollectionsWithVideos(2, testVideos);

        SetupOtherEmptyRepositories();
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testVideos);
        _mockCollectionRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(testCollections);

        var exportPath = Path.Combine(_testExportFolder, "collections_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath);

        // Assert
        result.Should().BeTrue();
        var export = await DeserializeExport(exportPath);

        export.Collections.Should().HaveCount(2);
        export.Collections[0].VideoUrls.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ExportLibraryAsync_WithSettings_ShouldIncludeSettings()
    {
        // Arrange
        SetupEmptyRepositories();
        var exportPath = Path.Combine(_testExportFolder, "with_settings_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath, includeSettings: true);

        // Assert
        result.Should().BeTrue();
        var export = await DeserializeExport(exportPath);

        export.Settings.Should().NotBeNull();
        export.Settings!.MaxConcurrentDownloads.Should().Be(3);
    }

    [Fact]
    public async Task ExportLibraryAsync_WithoutSettings_ShouldNotIncludeSettings()
    {
        // Arrange
        SetupEmptyRepositories();
        var exportPath = Path.Combine(_testExportFolder, "without_settings_export.json");

        // Act
        var result = await _service.ExportLibraryAsync(exportPath, includeSettings: false);

        // Assert
        result.Should().BeTrue();
        var export = await DeserializeExport(exportPath);

        export.Settings.Should().BeNull();
    }

    [Fact]
    public async Task ExportLibraryToStreamAsync_ShouldWriteToStream()
    {
        // Arrange
        SetupEmptyRepositories();
        using var stream = new MemoryStream();

        // Act
        var export = await _service.ExportLibraryToStreamAsync(stream, includeSettings: true);

        // Assert
        export.Should().NotBeNull();
        export.Metadata.Should().NotBeNull();
        stream.Length.Should().BeGreaterThan(0);

        // Verify stream can be deserialized
        stream.Position = 0;
        var deserialized = await JsonSerializer.DeserializeAsync<LibraryExport>(stream);
        deserialized.Should().NotBeNull();
    }

    [Fact]
    public async Task ExportLibraryAsync_WhenCancelled_ShouldThrowOperationCancelledException()
    {
        // Arrange
        SetupEmptyRepositories();
        var exportPath = Path.Combine(_testExportFolder, "cancelled_export.json");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await _service.ExportLibraryAsync(exportPath, cancellationToken: cts.Token));
    }

    #endregion

    #region Import Tests - Skip Strategy

    [Fact]
    public async Task ImportLibraryAsync_WithEmptyFile_ShouldReturnSuccessWithZeroImports()
    {
        // Arrange
        var exportPath = await CreateEmptyExportFile();
        SetupEmptyRepositories();

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Skip);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Statistics.TotalImported.Should().Be(0);
    }

    [Fact]
    public async Task ImportLibraryAsync_WithVideos_SkipStrategy_ShouldImportNewVideos()
    {
        // Arrange
        var exportPath = await CreateExportFileWithVideos(3);

        // Setup repositories to indicate no existing videos
        _mockVideoRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>())).ReturnsAsync((Video?)null);
        _mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<Video>())).ReturnsAsync((Video v) => v);
        SetupOtherEmptyRepositories();

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Skip);

        // Assert
        result.Success.Should().BeTrue();
        result.Statistics.VideosImported.Should().Be(3);
        result.Statistics.VideosSkipped.Should().Be(0);
        _mockVideoRepository.Verify(x => x.AddAsync(It.IsAny<Video>()), Times.Exactly(3));
    }

    [Fact]
    public async Task ImportLibraryAsync_WithExistingVideos_SkipStrategy_ShouldSkipExisting()
    {
        // Arrange
        var exportPath = await CreateExportFileWithVideos(3);
        var existingVideo = new Video
        {
            Id = 1,
            Url = "https://youtube.com/watch?v=test1",
            Title = "Existing Video",
            Status = DownloadStatus.Complete,
            CreatedAt = DateTime.UtcNow
        };

        // Setup first video to exist, others to not exist
        _mockVideoRepository.Setup(x => x.GetByUrlAsync("https://youtube.com/watch?v=test1"))
            .ReturnsAsync(existingVideo);
        _mockVideoRepository.Setup(x => x.GetByUrlAsync(It.Is<string>(url => url != "https://youtube.com/watch?v=test1")))
            .ReturnsAsync((Video?)null);
        _mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<Video>())).ReturnsAsync((Video v) => v);
        SetupOtherEmptyRepositories();

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Skip);

        // Assert
        result.Success.Should().BeTrue();
        result.Statistics.VideosImported.Should().Be(2);
        result.Statistics.VideosSkipped.Should().Be(1);
        _mockVideoRepository.Verify(x => x.AddAsync(It.IsAny<Video>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ImportLibraryAsync_WithChannels_ShouldImportChannels()
    {
        // Arrange
        var exportPath = await CreateExportFileWithChannels(2);

        _mockChannelRepository.Setup(x => x.GetByUrlAsync(It.IsAny<string>())).ReturnsAsync((Channel?)null);
        _mockChannelRepository.Setup(x => x.AddAsync(It.IsAny<Channel>())).ReturnsAsync((Channel c) => c);
        SetupOtherEmptyRepositories();
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Video>());

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Skip);

        // Assert
        result.Success.Should().BeTrue();
        result.Statistics.ChannelsImported.Should().Be(2);
        _mockChannelRepository.Verify(x => x.AddAsync(It.IsAny<Channel>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ImportLibraryAsync_WithTags_ShouldImportTags()
    {
        // Arrange
        var exportPath = await CreateExportFileWithTags(3);

        _mockTagRepository.Setup(x => x.GetByNameAsync(It.IsAny<string>())).ReturnsAsync((Tag?)null);
        _mockTagRepository.Setup(x => x.AddAsync(It.IsAny<Tag>())).ReturnsAsync((Tag t) => t);
        SetupOtherEmptyRepositories();
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Video>());

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Skip);

        // Assert
        result.Success.Should().BeTrue();
        result.Statistics.TagsImported.Should().Be(3);
        _mockTagRepository.Verify(x => x.AddAsync(It.IsAny<Tag>()), Times.Exactly(3));
    }

    #endregion

    #region Import Tests - Overwrite Strategy

    [Fact]
    public async Task ImportLibraryAsync_WithExistingVideos_OverwriteStrategy_ShouldUpdateExisting()
    {
        // Arrange
        var exportPath = await CreateExportFileWithVideos(2);
        var existingVideo = new Video
        {
            Id = 1,
            Url = "https://youtube.com/watch?v=test1",
            Title = "Old Title",
            Status = DownloadStatus.Complete,
            CreatedAt = DateTime.UtcNow
        };

        _mockVideoRepository.Setup(x => x.GetByUrlAsync("https://youtube.com/watch?v=test1"))
            .ReturnsAsync(existingVideo);
        _mockVideoRepository.Setup(x => x.GetByUrlAsync(It.Is<string>(url => url != "https://youtube.com/watch?v=test1")))
            .ReturnsAsync((Video?)null);
        _mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<Video>())).ReturnsAsync((Video v) => v);
        _mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<Video>())).ReturnsAsync((Video v) => v);
        SetupOtherEmptyRepositories();

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Overwrite);

        // Assert
        result.Success.Should().BeTrue();
        result.Statistics.VideosUpdated.Should().Be(1);
        result.Statistics.VideosImported.Should().Be(1);
        _mockVideoRepository.Verify(x => x.UpdateAsync(It.IsAny<Video>()), Times.Once());
    }

    #endregion

    #region Import Tests - Merge Strategy

    [Fact]
    public async Task ImportLibraryAsync_MergeStrategy_ShouldMergeData()
    {
        // Arrange
        var exportPath = await CreateExportFileWithVideos(2);
        var existingVideo = new Video
        {
            Id = 1,
            Url = "https://youtube.com/watch?v=test1",
            Title = "Existing Title",
            Status = DownloadStatus.Complete,
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            IsFavorite = true
        };

        _mockVideoRepository.Setup(x => x.GetByUrlAsync("https://youtube.com/watch?v=test1"))
            .ReturnsAsync(existingVideo);
        _mockVideoRepository.Setup(x => x.GetByUrlAsync(It.Is<string>(url => url != "https://youtube.com/watch?v=test1")))
            .ReturnsAsync((Video?)null);
        _mockVideoRepository.Setup(x => x.UpdateAsync(It.IsAny<Video>())).ReturnsAsync((Video v) => v);
        _mockVideoRepository.Setup(x => x.AddAsync(It.IsAny<Video>())).ReturnsAsync((Video v) => v);
        SetupOtherEmptyRepositories();

        // Act
        var result = await _service.ImportLibraryAsync(exportPath, ImportMergeStrategy.Merge);

        // Assert
        result.Success.Should().BeTrue();
        result.Statistics.VideosUpdated.Should().Be(1);
        _mockVideoRepository.Verify(x => x.UpdateAsync(It.Is<Video>(v => v.IsFavorite == true)), Times.Once());
    }

    #endregion

    #region Validation Tests

    [Fact]
    public async Task ValidateExportFileAsync_WithValidFile_ShouldReturnTrue()
    {
        // Arrange
        var exportPath = await CreateEmptyExportFile();

        // Act
        var result = await _service.ValidateExportFileAsync(exportPath);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateExportFileAsync_WithInvalidJson_ShouldReturnFalse()
    {
        // Arrange
        var invalidPath = Path.Combine(_testExportFolder, "invalid.json");
        await File.WriteAllTextAsync(invalidPath, "{ invalid json }");

        // Act
        var result = await _service.ValidateExportFileAsync(invalidPath);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateExportFileAsync_WithNonExistentFile_ShouldReturnFalse()
    {
        // Arrange
        var nonExistentPath = Path.Combine(_testExportFolder, "nonexistent.json");

        // Act
        var result = await _service.ValidateExportFileAsync(nonExistentPath);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetExportMetadataAsync_WithValidFile_ShouldReturnMetadata()
    {
        // Arrange
        var exportPath = await CreateEmptyExportFile();

        // Act
        var metadata = await _service.GetExportMetadataAsync(exportPath);

        // Assert
        metadata.Should().NotBeNull();
        metadata!.Version.Should().Be("1.0");
        metadata.ExportedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task GetExportMetadataAsync_WithInvalidFile_ShouldReturnNull()
    {
        // Arrange
        var invalidPath = Path.Combine(_testExportFolder, "invalid_metadata.json");
        await File.WriteAllTextAsync(invalidPath, "{ invalid }");

        // Act
        var metadata = await _service.GetExportMetadataAsync(invalidPath);

        // Assert
        metadata.Should().BeNull();
    }

    #endregion

    #region Helper Methods

    private void SetupEmptyRepositories()
    {
        _mockVideoRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Video>());
        _mockChannelRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Channel>());
        _mockPlaylistRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Playlist>());
        _mockTagRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Tag>());
        _mockCollectionRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Collection>());
        _mockProfileRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<DownloadProfile>());
    }

    private void SetupOtherEmptyRepositories()
    {
        _mockChannelRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Channel>());
        _mockPlaylistRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Playlist>());
        _mockTagRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Tag>());
        _mockCollectionRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<Collection>());
        _mockProfileRepository.Setup(x => x.GetAllAsync()).ReturnsAsync(new List<DownloadProfile>());
    }

    private List<Video> CreateTestVideos(int count)
    {
        var videos = new List<Video>();
        for (int i = 1; i <= count; i++)
        {
            videos.Add(new Video
            {
                Id = i,
                Url = $"https://youtube.com/watch?v=test{i}",
                Title = $"Test Video {i}",
                Description = $"Description {i}",
                Status = DownloadStatus.Complete,
                CreatedAt = DateTime.UtcNow.AddDays(-i),
                Duration = TimeSpan.FromMinutes(5 * i)
            });
        }
        return videos;
    }

    private List<Channel> CreateTestChannels(int count)
    {
        var channels = new List<Channel>();
        for (int i = 1; i <= count; i++)
        {
            channels.Add(new Channel
            {
                Id = i,
                Url = $"https://youtube.com/channel/test{i}",
                Name = $"Test Channel {i}",
                Description = $"Channel Description {i}",
                IsSubscribed = i % 2 == 0,
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            });
        }
        return channels;
    }

    private List<Playlist> CreateTestPlaylistsWithVideos(int count, List<Video> videos)
    {
        var playlists = new List<Playlist>();
        for (int i = 1; i <= count; i++)
        {
            var playlist = new Playlist
            {
                Id = i,
                Url = $"https://youtube.com/playlist?list=test{i}",
                Name = $"Test Playlist {i}",
                Description = $"Playlist Description {i}",
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            };

            // Add some videos to playlist
            foreach (var video in videos.Take(2))
            {
                playlist.PlaylistVideos.Add(new PlaylistVideo
                {
                    PlaylistId = playlist.Id,
                    Playlist = playlist,
                    VideoId = video.Id,
                    Video = video,
                    Position = videos.IndexOf(video)
                });
            }

            playlists.Add(playlist);
        }
        return playlists;
    }

    private List<Tag> CreateTestTags(int count)
    {
        var tags = new List<Tag>();
        for (int i = 1; i <= count; i++)
        {
            tags.Add(new Tag
            {
                Id = i,
                Name = $"Tag{i}",
                Color = $"#FF00{i:X2}",
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            });
        }
        return tags;
    }

    private List<Collection> CreateTestCollectionsWithVideos(int count, List<Video> videos)
    {
        var collections = new List<Collection>();
        for (int i = 1; i <= count; i++)
        {
            var collection = new Collection
            {
                Id = i,
                Name = $"Collection {i}",
                Description = $"Collection Description {i}",
                Color = $"#00FF{i:X2}",
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            };

            // Add some videos to collection
            foreach (var video in videos.Take(3))
            {
                collection.Videos.Add(video);
            }

            collections.Add(collection);
        }
        return collections;
    }

    private async Task<string> CreateEmptyExportFile()
    {
        var export = new LibraryExport
        {
            Metadata = new ExportMetadata
            {
                Version = "1.0",
                ExportedAt = DateTime.UtcNow,
                VideoCount = 0,
                ChannelCount = 0,
                PlaylistCount = 0,
                TagCount = 0,
                CollectionCount = 0
            }
        };

        var filePath = Path.Combine(_testExportFolder, "empty_test_export.json");
        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    private async Task<string> CreateExportFileWithVideos(int count)
    {
        var export = new LibraryExport
        {
            Metadata = new ExportMetadata
            {
                Version = "1.0",
                ExportedAt = DateTime.UtcNow,
                VideoCount = count,
                ChannelCount = 0,
                PlaylistCount = 0,
                TagCount = 0,
                CollectionCount = 0
            }
        };

        for (int i = 1; i <= count; i++)
        {
            export.Videos.Add(new ExportVideo
            {
                Url = $"https://youtube.com/watch?v=test{i}",
                Title = $"Test Video {i}",
                Description = $"Description {i}",
                Status = DownloadStatus.Complete,
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            });
        }

        var filePath = Path.Combine(_testExportFolder, $"videos_{count}_export.json");
        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    private async Task<string> CreateExportFileWithChannels(int count)
    {
        var export = new LibraryExport
        {
            Metadata = new ExportMetadata
            {
                Version = "1.0",
                ExportedAt = DateTime.UtcNow,
                VideoCount = 0,
                ChannelCount = count,
                PlaylistCount = 0,
                TagCount = 0,
                CollectionCount = 0
            }
        };

        for (int i = 1; i <= count; i++)
        {
            export.Channels.Add(new ExportChannel
            {
                Url = $"https://youtube.com/channel/test{i}",
                Name = $"Test Channel {i}",
                Description = $"Channel Description {i}",
                IsSubscribed = true,
                AutoDownload = false,
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            });
        }

        var filePath = Path.Combine(_testExportFolder, $"channels_{count}_export.json");
        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    private async Task<string> CreateExportFileWithTags(int count)
    {
        var export = new LibraryExport
        {
            Metadata = new ExportMetadata
            {
                Version = "1.0",
                ExportedAt = DateTime.UtcNow,
                VideoCount = 0,
                ChannelCount = 0,
                PlaylistCount = 0,
                TagCount = count,
                CollectionCount = 0
            }
        };

        for (int i = 1; i <= count; i++)
        {
            export.Tags.Add(new ExportTag
            {
                Name = $"Tag{i}",
                Color = $"#FF00{i:X2}",
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            });
        }

        var filePath = Path.Combine(_testExportFolder, $"tags_{count}_export.json");
        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    private async Task<LibraryExport> DeserializeExport(string filePath)
    {
        var json = await File.ReadAllTextAsync(filePath);
        return JsonSerializer.Deserialize<LibraryExport>(json)!;
    }

    #endregion
}
