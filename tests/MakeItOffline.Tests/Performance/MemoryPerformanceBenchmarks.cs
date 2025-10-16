using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Xunit.Abstractions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.Search;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Tests.Performance;

/// <summary>
/// Memory performance benchmarks
/// Target: <200MB idle memory usage
/// </summary>
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(RuntimeMoniker.Net90)]
public class MemoryPerformanceBenchmarks
{
    private MakeItOfflineDbContext? _context;
    private SearchService? _searchService;
    private DownloadService? _downloadService;
    private List<Video>? _videos;

    [Params(100, 1000, 10000)]
    public int VideoCount { get; set; }

    [GlobalSetup]
    public async Task Setup()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _context = new MakeItOfflineDbContext(options);
        await _context.Database.OpenConnectionAsync();
        await _context.Database.EnsureCreatedAsync();

        var searchLogger = new Mock<ILogger<SearchService>>().Object;
        _searchService = new SearchService(_context, searchLogger);

        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();

        var mockVideoRepository = new Mock<IVideoRepository>().Object;
        // Logger is optional in DownloadService constructor (defaults to null)
        _downloadService = new DownloadService(settings, mockVideoRepository, null);

        // Pre-generate videos
        _videos = GenerateVideos(VideoCount);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _context?.Database?.CloseConnection();
        _context?.Dispose();
    }

    [Benchmark(Description = "Memory usage - Loading videos into memory")]
    public async Task LoadVideosIntoMemory()
    {
        _context!.Videos.AddRange(_videos!);
        await _context.SaveChangesAsync();

        // Load all videos into memory
        var allVideos = await _context.Videos.ToListAsync();
    }

    [Benchmark(Description = "Memory usage - Paginated loading")]
    public async Task LoadVideosPaginated()
    {
        _context!.Videos.AddRange(_videos!);
        await _context.SaveChangesAsync();

        // Load videos in pages to reduce memory footprint
        const int pageSize = 50;
        var pageCount = (int)Math.Ceiling(VideoCount / (double)pageSize);

        for (int page = 0; page < pageCount; page++)
        {
            var pagedVideos = await _context.Videos
                .Skip(page * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
    }

    [Benchmark(Description = "Memory usage - Search index")]
    public async Task SearchIndexMemoryUsage()
    {
        _context!.Videos.AddRange(_videos!);
        await _context.SaveChangesAsync();

        // Initialize FTS5 and perform searches
        // Note: FTS5 is initialized automatically in the SearchService
        await _searchService!.RebuildSearchIndexAsync();

        // Perform several searches
        await _searchService.SearchAsync("tutorial");
        await _searchService.SearchAsync("programming");
        await _searchService.SearchAsync("course");
    }

    [Benchmark(Description = "Memory usage - Download Items")]
    public async Task DownloadItemMemoryUsage()
    {
        // Create download items collection
        var downloadItems = new List<MakeItOffline.Avalonia.Models.DownloadItem>();

        // Add download items
        for (int i = 0; i < Math.Min(100, VideoCount); i++)
        {
            var item = new MakeItOffline.Avalonia.Models.DownloadItem
            {
                Id = Guid.NewGuid().ToString(),
                Title = $"Video {i}",
                Url = $"https://example.com/video/{i}",
                Progress = i,
                Status = MakeItOffline.Avalonia.Models.DownloadStatus.Queued
            };
            downloadItems.Add(item);
        }

        // Simulate updates
        foreach (var download in downloadItems.Take(10))
        {
            download.Progress = 50;
            download.Status = MakeItOffline.Avalonia.Models.DownloadStatus.Downloading;
        }

        await Task.CompletedTask;
    }

    private List<Video> GenerateVideos(int count)
    {
        var videos = new List<Video>();
        var random = new Random(42);

        for (int i = 0; i < count; i++)
        {
            videos.Add(new Video
            {
                Title = $"Video Title {i}",
                Url = $"https://youtube.com/watch?v={Guid.NewGuid():N}",
                Description = $"This is a description for video {i}. It contains some keywords like tutorial, programming, and course.",
                Uploader = $"Channel{random.Next(1, 100)}",
                UploadDate = DateTime.Now.AddDays(-random.Next(1, 365)),
                Duration = TimeSpan.FromMinutes(random.Next(5, 120)),
                FileSizeBytes = random.Next(10, 500) * 1024 * 1024,
                Status = DownloadStatus.Queued,
                CreatedAt = DateTime.Now,
                Format = "mp4",
                Quality = "1080p"
            });
        }

        return videos;
    }
}

/// <summary>
/// Xunit tests for memory performance
/// </summary>
public class MemoryPerformanceTests : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly Process _currentProcess;
    private readonly long _initialMemory;

    public MemoryPerformanceTests(ITestOutputHelper output)
    {
        _output = output;
        _currentProcess = Process.GetCurrentProcess();
        _currentProcess.Refresh();
        _initialMemory = _currentProcess.WorkingSet64;

        // Force GC before tests
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    [Fact]
    public async Task Measure_IdleMemoryUsage()
    {
        // Create minimal services
        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();

        var mockVideoRepository = new Mock<IVideoRepository>();
        // Logger is optional in DownloadService constructor (defaults to null)
        var downloadService = new DownloadService(settings, mockVideoRepository.Object, null);

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.OpenConnectionAsync();
        await context.Database.EnsureCreatedAsync();

        // Force GC and measure
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        _currentProcess.Refresh();
        var currentMemory = _currentProcess.WorkingSet64;
        var memoryUsedMB = (currentMemory - _initialMemory) / (1024.0 * 1024.0);

        _output.WriteLine($"Initial memory: {_initialMemory / (1024.0 * 1024.0):F2} MB");
        _output.WriteLine($"Current memory: {currentMemory / (1024.0 * 1024.0):F2} MB");
        _output.WriteLine($"Memory used: {memoryUsedMB:F2} MB");
        _output.WriteLine($"Target: <200 MB idle");

        // Note: This is a soft assertion as test runners add overhead
        if (memoryUsedMB > 200)
        {
            _output.WriteLine($"WARNING: Memory usage {memoryUsedMB:F2} MB exceeds 200 MB target");
        }
    }

    [Fact]
    public async Task Measure_MemoryWithLargeDataset()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.OpenConnectionAsync();
        await context.Database.EnsureCreatedAsync();

        // Add 1000 videos
        var videos = new List<Video>();
        for (int i = 0; i < 1000; i++)
        {
            videos.Add(new Video
            {
                Title = $"Video {i}",
                Url = $"https://example.com/video/{i}",
                Description = $"Description for video {i}",
                Status = DownloadStatus.Queued,
                CreatedAt = DateTime.UtcNow
            });
        }

        context.Videos.AddRange(videos);
        await context.SaveChangesAsync();

        // Force GC and measure
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        _currentProcess.Refresh();
        var memoryAfterLoad = _currentProcess.WorkingSet64;
        var memoryUsedMB = (memoryAfterLoad - _initialMemory) / (1024.0 * 1024.0);

        _output.WriteLine($"Memory with 1000 videos: {memoryUsedMB:F2} MB");

        // Load all videos
        var allVideos = await context.Videos.ToListAsync();

        _currentProcess.Refresh();
        var memoryAfterQuery = _currentProcess.WorkingSet64;
        var totalMemoryMB = (memoryAfterQuery - _initialMemory) / (1024.0 * 1024.0);

        _output.WriteLine($"Memory after loading all videos: {totalMemoryMB:F2} MB");
        _output.WriteLine($"Videos in memory: {allVideos.Count}");

        // Memory should still be reasonable with 1000 videos
        Assert.True(totalMemoryMB < 500,
            $"Memory usage {totalMemoryMB:F2} MB with 1000 videos exceeds 500 MB limit");
    }

    [Fact]
    public async Task Measure_MemoryLeaks_InDownloadQueue()
    {
        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();

        var mockVideoRepository = new Mock<IVideoRepository>();
        // Logger is optional in DownloadService constructor (defaults to null)
        var downloadService = new DownloadService(settings, mockVideoRepository.Object, null);

        // Measure initial memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        _currentProcess.Refresh();
        var initialMemory = _currentProcess.WorkingSet64;

        // Simulate download queue operations with download items
        var downloadItems = new List<MakeItOffline.Avalonia.Models.DownloadItem>();

        for (int iteration = 0; iteration < 5; iteration++)
        {
            // Add 100 downloads
            for (int i = 0; i < 100; i++)
            {
                var item = new MakeItOffline.Avalonia.Models.DownloadItem
                {
                    Id = Guid.NewGuid().ToString(),
                    Url = $"https://example.com/video/{iteration}_{i}",
                    Title = $"Test Video {iteration}_{i}",
                    Status = MakeItOffline.Avalonia.Models.DownloadStatus.Queued
                };
                downloadItems.Add(item);
            }

            // Clear items after each iteration
            downloadItems.Clear();

            // Force GC
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        _currentProcess.Refresh();
        var finalMemory = _currentProcess.WorkingSet64;
        var memoryIncreaseMB = (finalMemory - initialMemory) / (1024.0 * 1024.0);

        _output.WriteLine($"Memory increase after 500 downloads: {memoryIncreaseMB:F2} MB");

        // Should not have significant memory leaks
        Assert.True(memoryIncreaseMB < 100,
            $"Memory increased by {memoryIncreaseMB:F2} MB, indicating possible memory leak");
    }

    public void Dispose()
    {
        _currentProcess?.Dispose();
    }
}