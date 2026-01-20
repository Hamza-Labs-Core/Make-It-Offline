using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.UI.Tests.Fixtures;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Integration;

/// <summary>
/// Integration tests for database operations from the UI layer.
/// </summary>
public class DatabaseIntegrationTests : AvaloniaTestBase, IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _dbFixture;

    public DatabaseIntegrationTests(DatabaseFixture dbFixture)
    {
        _dbFixture = dbFixture;
    }

    [AvaloniaFact]
    public async Task AddVideo_ShouldPersistToDatabase()
    {
        // Arrange
        using var context = _dbFixture.CreateNewContext();
        var contextFactory = _dbFixture.CreateContextFactory();
        var videoRepo = new VideoRepository(contextFactory);

        var video = TestDataGenerator.CreateTestVideo("Test Video", DownloadStatus.Queued);

        // Act
        var savedVideo = await videoRepo.AddAsync(video);
        await context.SaveChangesAsync();

        // Assert
        savedVideo.Id.Should().BeGreaterThan(0, "video should have database-generated ID");

        // Verify it's actually in the database
        var retrieved = await videoRepo.GetByIdAsync(savedVideo.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Title.Should().Be("Test Video");
        retrieved.Status.Should().Be(DownloadStatus.Queued);
    }

    [AvaloniaFact]
    public async Task UpdateVideoStatus_ShouldUpdateDatabase()
    {
        // Arrange
        using var context = _dbFixture.CreateNewContext();
        var contextFactory = _dbFixture.CreateContextFactory();
        var videoRepo = new VideoRepository(contextFactory);

        var video = TestDataGenerator.CreateTestVideo("Test Video", DownloadStatus.Downloading);
        await videoRepo.AddAsync(video);
        await context.SaveChangesAsync();

        // Act - Update status
        video.Status = DownloadStatus.Complete;
        video.FilePath = "/downloads/test-video.mp4";
        video.DownloadedAt = DateTime.UtcNow;
        await videoRepo.UpdateAsync(video);
        await context.SaveChangesAsync();

        // Assert
        var updated = await videoRepo.GetByIdAsync(video.Id);
        updated!.Status.Should().Be(DownloadStatus.Complete);
        updated.FilePath.Should().Be("/downloads/test-video.mp4");
        updated.DownloadedAt.Should().NotBeNull();
    }

    [AvaloniaFact]
    public async Task DeleteVideo_ShouldRemoveFromDatabase()
    {
        // Arrange
        using var context = _dbFixture.CreateNewContext();
        var contextFactory = _dbFixture.CreateContextFactory();
        var videoRepo = new VideoRepository(contextFactory);

        var video = TestDataGenerator.CreateTestVideo("Test Video", DownloadStatus.Complete);
        await videoRepo.AddAsync(video);
        await context.SaveChangesAsync();

        var videoId = video.Id;

        // Act
        await videoRepo.DeleteAsync(videoId);
        await context.SaveChangesAsync();

        // Assert
        var deleted = await videoRepo.GetByIdAsync(videoId);
        deleted.Should().BeNull("video should be deleted from database");
    }

    [AvaloniaFact]
    public async Task LoadExistingVideos_ShouldPopulateFromDatabase()
    {
        // Arrange
        using var context = _dbFixture.CreateNewContext();
        var contextFactory = _dbFixture.CreateContextFactory();
        var videoRepo = new VideoRepository(contextFactory);

        // Add test videos to database
        await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo("Video 1", DownloadStatus.Complete));
        await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo("Video 2", DownloadStatus.Downloading));
        await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo("Video 3", DownloadStatus.Queued));
        await context.SaveChangesAsync();

        // Act - Load videos
        var allVideos = await videoRepo.GetAllAsync();

        // Assert
        allVideos.Count().Should().BeGreaterThanOrEqualTo(3);
    }

    [AvaloniaFact]
    public async Task SearchVideos_ShouldQueryDatabase()
    {
        // Arrange
        using var context = _dbFixture.CreateNewContext();
        var contextFactory = _dbFixture.CreateContextFactory();
        var videoRepo = new VideoRepository(contextFactory);

        await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo("Python Tutorial", DownloadStatus.Complete));
        await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo("JavaScript Guide", DownloadStatus.Complete));
        await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo("Advanced Python", DownloadStatus.Complete));
        await context.SaveChangesAsync();

        // Act - Search for "Python" using paged search
        var searchResults = await videoRepo.SearchPagedAsync("Python", 0, 100, VideoSortBy.Title, true, null);

        // Assert
        searchResults.Count().Should().BeGreaterThanOrEqualTo(2);
        searchResults.Should().OnlyContain(v => v.Title.Contains("Python"));
    }

    [AvaloniaFact]
    public async Task LibraryViewModel_LoadVideos_ShouldQueryDatabase()
    {
        // Arrange
        using var context = _dbFixture.CreateNewContext();
        var contextFactory = _dbFixture.CreateContextFactory();
        var videoRepo = new VideoRepository(contextFactory);

        // Add test videos
        for (int i = 1; i <= 10; i++)
        {
            await videoRepo.AddAsync(TestDataGenerator.CreateTestVideo($"Video {i}", DownloadStatus.Complete));
        }
        await context.SaveChangesAsync();

        // Act - Create LibraryViewModel (integration test)
        var viewModel = RunOnUIThread(() => new LibraryViewModel(videoRepo, contextFactory));
        await Task.Delay(300); // Wait for async initialization
        WaitForIdle();

        // Assert
        viewModel.Videos.Should().NotBeEmpty("ViewModel should load videos from database");
        viewModel.TotalCount.Should().BeGreaterThanOrEqualTo(10);
    }
}
