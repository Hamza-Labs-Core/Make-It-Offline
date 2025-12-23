using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Xunit.Abstractions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.Search;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Tests.Performance;

/// <summary>
/// Performance benchmarks for application startup
/// Target: <2 seconds cold start
/// </summary>
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(RuntimeMoniker.Net90)]
public class StartupPerformanceBenchmarks
{
    private readonly string _tempDbPath;
    private readonly string _settingsPath;

    public StartupPerformanceBenchmarks()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"makeitoffline_bench_{Guid.NewGuid():N}.db");
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _settingsPath = Path.Combine(appDataPath, "Make-It-Offline-Benchmark");
    }

    [GlobalSetup]
    public void Setup()
    {
        // Clean up any previous benchmark artifacts
        if (File.Exists(_tempDbPath))
            File.Delete(_tempDbPath);

        if (Directory.Exists(_settingsPath))
            Directory.Delete(_settingsPath, true);

        Directory.CreateDirectory(_settingsPath);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        try
        {
            if (File.Exists(_tempDbPath))
                File.Delete(_tempDbPath);

            if (Directory.Exists(_settingsPath))
                Directory.Delete(_settingsPath, true);
        }
        catch
        {
            // Ignore cleanup errors in benchmarks
        }
    }

    [Benchmark(Description = "Cold start - Database initialization")]
    public async Task ColdStart_DatabaseInitialization()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite($"Data Source={_tempDbPath}")
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.EnsureCreatedAsync();

        // Initialize FTS5 tables
        await context.Database.ExecuteSqlRawAsync(@"
            CREATE VIRTUAL TABLE IF NOT EXISTS videos_fts USING fts5(
                video_id UNINDEXED,
                title,
                description,
                uploader,
                tags,
                content=Videos,
                content_rowid=Id,
                tokenize='porter unicode61'
            )");
    }

    [Benchmark(Description = "Cold start - Settings service initialization")]
    public async Task ColdStart_SettingsInitialization()
    {
        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();
    }

    [Benchmark(Description = "Cold start - Download service initialization")]
    public async Task ColdStart_DownloadServiceInitialization()
    {
        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();

        var mockVideoRepository = new Mock<IVideoRepository>();
        var mockLogger = new Mock<ILoggerService>();
        var downloadService = new DownloadService(settings, mockVideoRepository.Object, mockLogger.Object);
        // Service is ready to use immediately after construction
        await Task.CompletedTask;
    }

    [Benchmark(Description = "Warm start - Database with existing data")]
    public async Task WarmStart_DatabaseWithData()
    {
        // Pre-create database with data
        await PreSeedDatabase(1000);

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite($"Data Source={_tempDbPath}")
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.OpenConnectionAsync();

        // Simulate loading initial data
        var videoCount = await context.Videos.CountAsync();
        var firstVideos = await context.Videos.Take(50).ToListAsync();
    }

    [Benchmark(Description = "Service container initialization")]
    public async Task ServiceContainerInitialization()
    {
        // Simulate DI container setup
        var services = new Dictionary<Type, object>();

        // Register all services
        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();
        services[typeof(SettingsService)] = settingsService;
        services[typeof(AppSettings)] = settings;

        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite($"Data Source=:memory:")
            .Options;
        var dbContext = new MakeItOfflineDbContext(options);
        services[typeof(MakeItOfflineDbContext)] = dbContext;

        var mockVideoRepository = new Mock<IVideoRepository>().Object;
        var mockLogger = new Mock<ILoggerService>().Object;
        services[typeof(IVideoRepository)] = mockVideoRepository;
        services[typeof(DownloadService)] = new DownloadService(settings, mockVideoRepository, mockLogger);

        var searchLogger = new Mock<ILogger<SearchService>>().Object;
        services[typeof(SearchService)] = new SearchService(dbContext, searchLogger);

        // Skip ProfilesService as it's not critical for startup benchmark
    }

    private async Task PreSeedDatabase(int videoCount)
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite($"Data Source={_tempDbPath}")
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.EnsureCreatedAsync();

        // Add sample videos
        for (int i = 0; i < videoCount; i++)
        {
            context.Videos.Add(new MakeItOffline.Avalonia.Models.Data.Video
            {
                Title = $"Test Video {i}",
                Url = $"https://example.com/video/{i}",
                Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Queued,
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }
}

/// <summary>
/// Xunit test wrapper for startup performance measurements
/// </summary>
public class StartupPerformanceTests
{
    private readonly ITestOutputHelper _output;

    public StartupPerformanceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Measure_ApplicationStartupTime()
    {
        // Measure cold start time
        var stopwatch = Stopwatch.StartNew();

        // Initialize all core services
        var settingsService = new SettingsService();
        var settings = await settingsService.LoadSettingsAsync();

        var mockVideoRepository = new Mock<IVideoRepository>();
        var mockLogger = new Mock<ILoggerService>();
        var downloadService = new DownloadService(settings, mockVideoRepository.Object, mockLogger.Object);

        var tempDbPath = Path.GetTempFileName();
        try
        {
            var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
                .UseSqlite($"Data Source={tempDbPath}")
                .Options;

            using var context = new MakeItOfflineDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var searchLogger = new Mock<ILogger<SearchService>>();
            var searchService = new SearchService(context, searchLogger.Object);

            stopwatch.Stop();

            _output.WriteLine($"Cold start time: {stopwatch.ElapsedMilliseconds}ms");
            _output.WriteLine($"Target: <2000ms");

            // Assert - should be under 2 seconds
            Assert.True(stopwatch.ElapsedMilliseconds < 2000,
                $"Cold start time {stopwatch.ElapsedMilliseconds}ms exceeds 2000ms target");
        }
        finally
        {
            if (File.Exists(tempDbPath))
                File.Delete(tempDbPath);
        }
    }

    [Fact]
    public async Task Measure_WarmStartupTime()
    {
        var tempDbPath = Path.GetTempFileName();
        try
        {
            // First, create and populate database
            var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
                .UseSqlite($"Data Source={tempDbPath}")
                .Options;

            using (var context = new MakeItOfflineDbContext(options))
            {
                await context.Database.EnsureCreatedAsync();

                // Add some test data
                for (int i = 0; i < 100; i++)
                {
                    context.Videos.Add(new MakeItOffline.Avalonia.Models.Data.Video
                    {
                        Title = $"Test Video {i}",
                        Url = $"https://example.com/video/{i}",
                        Status = MakeItOffline.Avalonia.Models.Data.DownloadStatus.Queued,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                await context.SaveChangesAsync();
            }

            // Now measure warm start
            var stopwatch = Stopwatch.StartNew();

            using (var context = new MakeItOfflineDbContext(options))
            {
                await context.Database.OpenConnectionAsync();
                var videoCount = await context.Videos.CountAsync();

                var settingsService = new SettingsService();
                var settings = await settingsService.LoadSettingsAsync();

                stopwatch.Stop();

                _output.WriteLine($"Warm start time: {stopwatch.ElapsedMilliseconds}ms");
                _output.WriteLine($"Video count: {videoCount}");

                // Warm start should be faster
                Assert.True(stopwatch.ElapsedMilliseconds < 1000,
                    $"Warm start time {stopwatch.ElapsedMilliseconds}ms exceeds 1000ms target");
            }
        }
        finally
        {
            if (File.Exists(tempDbPath))
                File.Delete(tempDbPath);
        }
    }
}