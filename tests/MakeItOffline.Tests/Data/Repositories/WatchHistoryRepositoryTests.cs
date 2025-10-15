using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace MakeItOffline.Tests.Data.Repositories;

/// <summary>
/// Integration tests for WatchHistoryRepository
/// Uses in-memory database for testing
/// </summary>
public class WatchHistoryRepositoryTests : IDisposable
{
    private readonly MakeItOfflineDbContext _context;
    private readonly WatchHistoryRepository _repository;
    private readonly Mock<ILogger<WatchHistoryRepository>> _loggerMock;

    public WatchHistoryRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new MakeItOfflineDbContext(options);
        _loggerMock = new Mock<ILogger<WatchHistoryRepository>>();
        _repository = new WatchHistoryRepository(_context, _loggerMock.Object);
    }

    [Fact]
    public async Task GetByVideoIdAsync_WithExistingVideo_ShouldReturnWatchHistory()
    {
        var video = CreateTestVideo();
        var watchHistory = new WatchHistory
        {
            VideoId = video.Id,
            LastPositionSeconds = 120,
            PercentComplete = 50,
            LastWatchedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            IsWatched = false,
            LastPlaybackSpeed = 1.0,
            TotalWatchTimeSeconds = 240,
            PlayCount = 2
        };

        _context.WatchHistories.Add(watchHistory);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByVideoIdAsync(video.Id);

        result.Should().NotBeNull();
        result!.VideoId.Should().Be(video.Id);
        result.LastPositionSeconds.Should().Be(120);
        result.PercentComplete.Should().Be(50);
    }

    [Fact]
    public async Task GetByVideoIdAsync_WithNonExistentVideo_ShouldReturnNull()
    {
        var result = await _repository.GetByVideoIdAsync(99999);

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdatePositionAsync_WithNewVideo_ShouldCreateWatchHistory()
    {
        var video = CreateTestVideo();

        await _repository.UpdatePositionAsync(video.Id, 60, 240, 1.0);

        var watchHistory = await _context.WatchHistories
            .FirstOrDefaultAsync(wh => wh.VideoId == video.Id);

        watchHistory.Should().NotBeNull();
        watchHistory!.LastPositionSeconds.Should().Be(60);
        watchHistory.PercentComplete.Should().BeApproximately(25, 0.1);
    }

    [Fact]
    public async Task UpdatePositionAsync_WithExistingVideo_ShouldUpdateWatchHistory()
    {
        var video = CreateTestVideo();
        var watchHistory = new WatchHistory
        {
            VideoId = video.Id,
            LastPositionSeconds = 30,
            PercentComplete = 10,
            LastWatchedAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            IsWatched = false,
            LastPlaybackSpeed = 1.0,
            TotalWatchTimeSeconds = 30,
            PlayCount = 1
        };

        _context.WatchHistories.Add(watchHistory);
        await _context.SaveChangesAsync();

        await _repository.UpdatePositionAsync(video.Id, 180, 200, 1.5);

        var updated = await _context.WatchHistories
            .FirstOrDefaultAsync(wh => wh.VideoId == video.Id);

        updated.Should().NotBeNull();
        updated!.LastPositionSeconds.Should().Be(180);
        updated.PercentComplete.Should().Be(90);
        updated.LastPlaybackSpeed.Should().Be(1.5);
    }

    [Fact]
    public async Task UpdatePositionAsync_WithOver90Percent_ShouldMarkAsWatched()
    {
        var video = CreateTestVideo();

        await _repository.UpdatePositionAsync(video.Id, 182, 200, 1.0);

        var watchHistory = await _context.WatchHistories
            .FirstOrDefaultAsync(wh => wh.VideoId == video.Id);

        watchHistory.Should().NotBeNull();
        watchHistory!.IsWatched.Should().BeTrue();
        watchHistory.PercentComplete.Should().BeGreaterThanOrEqualTo(90);
    }

    [Fact]
    public async Task SetWatchedAsync_ShouldMarkVideoAsWatched()
    {
        var video = CreateTestVideo();
        var watchHistory = new WatchHistory
        {
            VideoId = video.Id,
            LastPositionSeconds = 50,
            PercentComplete = 25,
            LastWatchedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            IsWatched = false,
            LastPlaybackSpeed = 1.0,
            TotalWatchTimeSeconds = 50,
            PlayCount = 1
        };

        _context.WatchHistories.Add(watchHistory);
        await _context.SaveChangesAsync();

        await _repository.SetWatchedAsync(video.Id, true);

        var updated = await _context.WatchHistories
            .FirstOrDefaultAsync(wh => wh.VideoId == video.Id);

        updated.Should().NotBeNull();
        updated!.IsWatched.Should().BeTrue();
        updated.PercentComplete.Should().Be(100);
    }

    [Fact]
    public async Task SetWatchedAsync_WithNonExistentVideo_ShouldCreateWatchHistory()
    {
        var video = CreateTestVideo();

        await _repository.SetWatchedAsync(video.Id, true);

        var watchHistory = await _context.WatchHistories
            .FirstOrDefaultAsync(wh => wh.VideoId == video.Id);

        watchHistory.Should().NotBeNull();
        watchHistory!.IsWatched.Should().BeTrue();
    }

    [Fact]
    public async Task GetContinueWatchingAsync_ShouldReturnInProgressVideos()
    {
        var video1 = CreateTestVideo("Video 1");
        var video2 = CreateTestVideo("Video 2");
        var video3 = CreateTestVideo("Video 3");

        _context.WatchHistories.AddRange(
            new WatchHistory
            {
                VideoId = video1.Id,
                LastPositionSeconds = 60,
                PercentComplete = 30,
                LastWatchedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                IsWatched = false,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 60,
                PlayCount = 1
            },
            new WatchHistory
            {
                VideoId = video2.Id,
                LastPositionSeconds = 180,
                PercentComplete = 95,
                LastWatchedAt = DateTime.UtcNow.AddHours(-1),
                CreatedAt = DateTime.UtcNow.AddHours(-1),
                IsWatched = true,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 200,
                PlayCount = 1
            },
            new WatchHistory
            {
                VideoId = video3.Id,
                LastPositionSeconds = 30,
                PercentComplete = 15,
                LastWatchedAt = DateTime.UtcNow.AddMinutes(-30),
                CreatedAt = DateTime.UtcNow.AddMinutes(-30),
                IsWatched = false,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 30,
                PlayCount = 1
            }
        );

        await _context.SaveChangesAsync();

        var results = await _repository.GetContinueWatchingAsync(includeWatched: false);

        results.Should().HaveCount(2);
        results.Should().Contain(wh => wh.VideoId == video1.Id);
        results.Should().Contain(wh => wh.VideoId == video3.Id);
        results.Should().NotContain(wh => wh.VideoId == video2.Id);
    }

    [Fact]
    public async Task GetRecentlyWatchedAsync_ShouldReturnVideosWatchedWithinDays()
    {
        var video1 = CreateTestVideo("Recent Video");
        var video2 = CreateTestVideo("Old Video");

        _context.WatchHistories.AddRange(
            new WatchHistory
            {
                VideoId = video1.Id,
                LastPositionSeconds = 100,
                PercentComplete = 50,
                LastWatchedAt = DateTime.UtcNow.AddDays(-3),
                CreatedAt = DateTime.UtcNow.AddDays(-3),
                IsWatched = false,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 100,
                PlayCount = 1
            },
            new WatchHistory
            {
                VideoId = video2.Id,
                LastPositionSeconds = 150,
                PercentComplete = 75,
                LastWatchedAt = DateTime.UtcNow.AddDays(-10),
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                IsWatched = false,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 150,
                PlayCount = 1
            }
        );

        await _context.SaveChangesAsync();

        var results = await _repository.GetRecentlyWatchedAsync(days: 7);

        results.Should().HaveCount(1);
        results.First().VideoId.Should().Be(video1.Id);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveWatchHistory()
    {
        var video = CreateTestVideo();
        var watchHistory = new WatchHistory
        {
            VideoId = video.Id,
            LastPositionSeconds = 50,
            PercentComplete = 25,
            LastWatchedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            IsWatched = false,
            LastPlaybackSpeed = 1.0,
            TotalWatchTimeSeconds = 50,
            PlayCount = 1
        };

        _context.WatchHistories.Add(watchHistory);
        await _context.SaveChangesAsync();

        await _repository.DeleteAsync(video.Id);

        var deleted = await _context.WatchHistories
            .FirstOrDefaultAsync(wh => wh.VideoId == video.Id);

        deleted.Should().BeNull();
    }

    [Fact]
    public async Task GetStatisticsAsync_ShouldReturnCorrectCounts()
    {
        var video1 = CreateTestVideo("Watched Video");
        var video2 = CreateTestVideo("In Progress Video");
        var video3 = CreateTestVideo("Old Watched Video");

        _context.WatchHistories.AddRange(
            new WatchHistory
            {
                VideoId = video1.Id,
                LastPositionSeconds = 200,
                PercentComplete = 100,
                LastWatchedAt = DateTime.UtcNow.AddDays(-2),
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                IsWatched = true,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 3600,
                PlayCount = 1
            },
            new WatchHistory
            {
                VideoId = video2.Id,
                LastPositionSeconds = 50,
                PercentComplete = 25,
                LastWatchedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                IsWatched = false,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 1800,
                PlayCount = 1
            },
            new WatchHistory
            {
                VideoId = video3.Id,
                LastPositionSeconds = 300,
                PercentComplete = 100,
                LastWatchedAt = DateTime.UtcNow.AddDays(-40),
                CreatedAt = DateTime.UtcNow.AddDays(-40),
                IsWatched = true,
                LastPlaybackSpeed = 1.0,
                TotalWatchTimeSeconds = 7200,
                PlayCount = 1
            }
        );

        await _context.SaveChangesAsync();

        var stats = await _repository.GetStatisticsAsync();

        stats.TotalVideosWatched.Should().Be(2);
        stats.TotalVideosInProgress.Should().Be(1);
        stats.TotalWatchTimeHours.Should().BeApproximately(3.5, 0.1);
        stats.VideosWatchedThisWeek.Should().Be(1);
    }

    private Video CreateTestVideo(string title = "Test Video")
    {
        var video = new Video
        {
            Url = $"https://example.com/{Guid.NewGuid()}",
            Title = title,
            Status = DownloadStatus.Complete,
            CreatedAt = DateTime.UtcNow
        };

        _context.Videos.Add(video);
        _context.SaveChanges();

        return video;
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
