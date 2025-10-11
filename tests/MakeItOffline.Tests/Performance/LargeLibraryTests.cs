using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Utilities;
using Xunit;
using Xunit.Abstractions;

namespace MakeItOffline.Tests.Performance;

/// <summary>
/// Large dataset performance tests to validate 100k+ video support
/// These tests verify that the application meets performance targets with large libraries
/// </summary>
public class LargeLibraryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly MakeItOfflineDbContext _context;
    private readonly VideoRepository _repository;
    private readonly VideoCacheService _cacheService;
    private readonly ITestOutputHelper _output;

    public LargeLibraryTests(ITestOutputHelper output)
    {
        _output = output;
        
        // Create in-memory database for testing
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new MakeItOfflineDbContext(options);
        _context.Database.EnsureCreated();
        
        _cacheService = new VideoCacheService();
        _repository = new VideoRepository(_context, _cacheService);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Startup_With100kVideos_ShouldComplete_LessThan2Seconds()
    {
        // Arrange - Generate 100k test videos
        _output.WriteLine("Generating 100,000 test videos...");
        var generationStopwatch = Stopwatch.StartNew();
        var videos = TestDataGenerator.GenerateVideosWithDistribution(100_000, completePercentage: 80);
        generationStopwatch.Stop();
        _output.WriteLine($"Generation time: {generationStopwatch.ElapsedMilliseconds}ms");

        _output.WriteLine("Inserting videos into database...");
        var insertStopwatch = Stopwatch.StartNew();
        _context.Videos.AddRange(videos);
        await _context.SaveChangesAsync();
        insertStopwatch.Stop();
        _output.WriteLine($"Insert time: {insertStopwatch.ElapsedMilliseconds}ms");

        // Act - Simulate application startup: load first page
        var startupStopwatch = Stopwatch.StartNew();
        
        var firstPage = await _repository.GetPagedAsync(
            skip: 0,
            take: 50,
            sortBy: VideoSortBy.DateDownloaded,
            descending: true);
        
        var totalCount = await _repository.GetTotalCountAsync();
        
        startupStopwatch.Stop();
        var startupTimeMs = startupStopwatch.ElapsedMilliseconds;

        // Assert
        firstPage.Should().HaveCount(50);
        totalCount.Should().Be(100_000);
        startupTimeMs.Should().BeLessThan(2000, $"Startup took {startupTimeMs}ms, should be < 2000ms");
        
        _output.WriteLine($"✅ Startup time with 100k videos: {startupTimeMs}ms");
    }

    [Fact]
    public async Task MemoryUsage_With100kVideos_ShouldBeLessThan500MB()
    {
        // Arrange
        var videos = TestDataGenerator.GenerateVideosWithDistribution(100_000, completePercentage: 80);
        _context.Videos.AddRange(videos);
        await _context.SaveChangesAsync();
        
        // Force garbage collection for accurate measurement
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        
        var beforeMemory = GC.GetTotalMemory(false);
        var beforeMemoryMB = beforeMemory / 1024.0 / 1024.0;

        // Act - Load multiple pages to simulate real usage
        var loadedVideos = 0;
        for (int page = 0; page < 20; page++) // Load 1000 videos total
        {
            var pageData = await _repository.GetPagedAsync(
                skip: page * 50,
                take: 50,
                sortBy: VideoSortBy.DateDownloaded,
                descending: true);
            loadedVideos += pageData.Count();
        }

        var afterMemory = GC.GetTotalMemory(false);
        var afterMemoryMB = afterMemory / 1024.0 / 1024.0;
        var memoryUsedMB = afterMemoryMB - beforeMemoryMB;

        // Assert
        loadedVideos.Should().Be(1000);
        memoryUsedMB.Should().BeLessThan(100, $"Memory usage was {memoryUsedMB:F2}MB for 1000 videos, should be < 100MB");
        
        // For full 100k dataset in memory, we'd expect ~500MB, but we only loaded 1k
        var extrapolatedMemory = memoryUsedMB * 100; // Extrapolate to 100k
        extrapolatedMemory.Should().BeLessThan(500, $"Extrapolated memory for 100k would be {extrapolatedMemory:F2}MB");
        
        _output.WriteLine($"Memory usage for 1,000 videos: {memoryUsedMB:F2}MB");
        _output.WriteLine($"Extrapolated for 100k videos: ~{extrapolatedMemory:F2}MB");
    }

    [Fact]
    public async Task QueryPerformance_With100kVideos_ShouldMeetTargets()
    {
        // Arrange
        var videos = TestDataGenerator.GenerateVideosWithDistribution(100_000, completePercentage: 80);
        _context.Videos.AddRange(videos);
        await _context.SaveChangesAsync();

        // Warm up queries to avoid first-time overhead
        await _repository.GetPagedAsync(skip: 0, take: 1);
        await _repository.GetTotalCountAsync();
        await _repository.SearchPagedAsync("warmup", skip: 0, take: 1);

        // Test 1: Paged query
        var pagedStopwatch = Stopwatch.StartNew();
        var pagedResult = await _repository.GetPagedAsync(skip: 5000, take: 50);
        pagedStopwatch.Stop();
        var pagedTimeMs = pagedStopwatch.ElapsedMilliseconds;
        
        // Test 2: Count query (should be cached)
        var countStopwatch = Stopwatch.StartNew();
        var count = await _repository.GetTotalCountAsync();
        countStopwatch.Stop();
        var countTimeMs = countStopwatch.ElapsedMilliseconds;
        
        // Test 3: Search query
        var searchStopwatch = Stopwatch.StartNew();
        var searchResult = await _repository.SearchPagedAsync("Guide", skip: 0, take: 50);
        searchStopwatch.Stop();
        var searchTimeMs = searchStopwatch.ElapsedMilliseconds;

        // Assert
        pagedResult.Should().HaveCount(50);
        pagedTimeMs.Should().BeLessThan(100, $"Paged query took {pagedTimeMs}ms, should be < 100ms");
        
        count.Should().Be(100_000);
        countTimeMs.Should().BeLessThan(50, $"Count query took {countTimeMs}ms, should be < 50ms");
        
        searchResult.Should().NotBeEmpty();
        searchTimeMs.Should().BeLessThan(200, $"Search query took {searchTimeMs}ms, should be < 200ms");
        
        _output.WriteLine($"✅ Paged query (100k dataset): {pagedTimeMs}ms");
        _output.WriteLine($"✅ Count query (100k dataset): {countTimeMs}ms");
        _output.WriteLine($"✅ Search query (100k dataset): {searchTimeMs}ms");
    }

    [Fact]
    public async Task ScrollPerformance_With100kVideos_ShouldLoadPagesQuickly()
    {
        // Arrange
        var videos = TestDataGenerator.GenerateVideosWithDistribution(100_000, completePercentage: 80);
        _context.Videos.AddRange(videos);
        await _context.SaveChangesAsync();

        // Act - Simulate scrolling through pages
        var totalStopwatch = Stopwatch.StartNew();
        var pageTimes = new System.Collections.Generic.List<long>();
        
        for (int page = 0; page < 10; page++)
        {
            var pageStopwatch = Stopwatch.StartNew();
            var pageData = await _repository.GetPagedAsync(
                skip: page * 50,
                take: 50,
                sortBy: VideoSortBy.DateDownloaded,
                descending: true);
            pageStopwatch.Stop();
            
            pageTimes.Add(pageStopwatch.ElapsedMilliseconds);
        }
        
        totalStopwatch.Stop();
        var avgPageTime = pageTimes.Average();
        var maxPageTime = pageTimes.Max();

        // Assert - Each page should load quickly
        avgPageTime.Should().BeLessThan(50, $"Average page load time was {avgPageTime:F2}ms");
        maxPageTime.Should().BeLessThan(100, $"Max page load time was {maxPageTime}ms");
        
        _output.WriteLine($"✅ Average page load time (10 pages): {avgPageTime:F2}ms");
        _output.WriteLine($"✅ Max page load time: {maxPageTime}ms");
        _output.WriteLine($"✅ Total time for 10 pages: {totalStopwatch.ElapsedMilliseconds}ms");
    }

    [Fact]
    public async Task CacheEffectiveness_With100kVideos_ShouldImprovePerformance()
    {
        // Arrange
        var videos = TestDataGenerator.GenerateVideosWithDistribution(100_000, completePercentage: 80);
        _context.Videos.AddRange(videos);
        await _context.SaveChangesAsync();

        // Act - First count (cache miss)
        var firstStopwatch = Stopwatch.StartNew();
        var count1 = await _repository.GetTotalCountAsync();
        firstStopwatch.Stop();
        var firstTimeMs = firstStopwatch.ElapsedMilliseconds;
        
        // Second count (cache hit)
        var secondStopwatch = Stopwatch.StartNew();
        var count2 = await _repository.GetTotalCountAsync();
        secondStopwatch.Stop();
        var secondTimeMs = secondStopwatch.ElapsedMilliseconds;
        
        // Third count (cache hit)
        var thirdStopwatch = Stopwatch.StartNew();
        var count3 = await _repository.GetTotalCountAsync();
        thirdStopwatch.Stop();
        var thirdTimeMs = thirdStopwatch.ElapsedMilliseconds;

        // Assert
        count1.Should().Be(100_000);
        count2.Should().Be(100_000);
        count3.Should().Be(100_000);
        
        // Cached queries should be faster or equal (both might be 0ms if very fast)
        secondTimeMs.Should().BeLessOrEqualTo(firstTimeMs, "Cached queries should not be slower");
        thirdTimeMs.Should().BeLessThan(10, $"Cached query took {thirdTimeMs}ms, should be < 10ms");
        
        _output.WriteLine($"First count (cache miss): {firstTimeMs}ms");
        _output.WriteLine($"Second count (cache hit): {secondTimeMs}ms");
        _output.WriteLine($"Third count (cache hit): {thirdTimeMs}ms");
        if (secondTimeMs > 0 && firstTimeMs > 0)
        {
            _output.WriteLine($"✅ Cache speedup: {firstTimeMs / (double)secondTimeMs:F2}x faster");
        }
        else
        {
            _output.WriteLine($"✅ Cache effectiveness: Queries too fast to measure accurately (both < 1ms)");
        }
    }
}
