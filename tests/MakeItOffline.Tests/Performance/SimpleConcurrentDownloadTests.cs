using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using Xunit.Abstractions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Fixtures;

namespace MakeItOffline.Tests.Performance;

/// <summary>
/// Simple concurrent download performance tests
/// </summary>
public class SimpleConcurrentDownloadTests
{
    private readonly ITestOutputHelper _output;

    public SimpleConcurrentDownloadTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    [InlineData(100)]
    public async Task Measure_ConcurrentQueueAdditions(int downloadCount)
    {
        // Setup
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var contextFactory = new TestDbContextFactory(options);

        var queueRepository = new DownloadQueueRepository(contextFactory);
        var videoRepository = new VideoRepository(contextFactory);

        var settings = new AppSettings
        {
            MaxConcurrentDownloads = 5,
            DownloadFolder = "/tmp/downloads"
        };

        // Use mock logger for DownloadService
        var mockLogger = new Mock<ILoggerService>();
        var downloadService = new DownloadService(settings, videoRepository, mockLogger.Object);
        var loggerService = new LoggerService();
        var throttleService = new DownloadThrottleService(settings, loggerService);
        var queueManager = new DownloadQueueManager(queueRepository, downloadService, loggerService, throttleService, settings);

        // Generate test URLs
        var testUrls = new List<string>();
        for (int i = 0; i < downloadCount; i++)
        {
            testUrls.Add($"https://www.youtube.com/watch?v=test{i:D6}");
        }

        // Measure concurrent additions
        var stopwatch = Stopwatch.StartNew();
        var tasks = new List<Task>();

        foreach (var url in testUrls)
        {
            tasks.Add(queueManager.AddToQueueAsync(url));
        }

        await Task.WhenAll(tasks);
        stopwatch.Stop();

        var queueSize = queueManager.QueueItems.Count;

        _output.WriteLine($"Added {downloadCount} downloads in {stopwatch.ElapsedMilliseconds}ms");
        _output.WriteLine($"Queue size: {queueSize}");
        _output.WriteLine($"Average time per download: {stopwatch.ElapsedMilliseconds / (double)downloadCount:F2}ms");

        // Assertions
        Assert.Equal(downloadCount, queueSize);
        Assert.True(stopwatch.ElapsedMilliseconds < downloadCount * 100,
            $"Adding {downloadCount} downloads took {stopwatch.ElapsedMilliseconds}ms");
    }

    [Fact]
    public async Task StressTest_ConcurrentQueueOperations()
    {
        // Setup with in-memory database
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var contextFactory = new TestDbContextFactory(options);

        var queueRepository = new DownloadQueueRepository(contextFactory);
        var videoRepository = new VideoRepository(contextFactory);

        var settings = new AppSettings
        {
            MaxConcurrentDownloads = 10,
            DownloadFolder = "/tmp/downloads"
        };

        // Use mock logger for DownloadService
        var mockLogger = new Mock<ILoggerService>();
        var downloadService = new DownloadService(settings, videoRepository, mockLogger.Object);
        var loggerService = new LoggerService();
        var throttleService = new DownloadThrottleService(settings, loggerService);
        var queueManager = new DownloadQueueManager(queueRepository, downloadService, loggerService, throttleService, settings);

        const int threadCount = 10;
        const int downloadsPerThread = 20;
        var barrier = new Barrier(threadCount);
        var errors = new ConcurrentBag<Exception>();

        var tasks = new Task[threadCount];

        for (int t = 0; t < threadCount; t++)
        {
            var threadId = t;
            tasks[t] = Task.Run(async () =>
            {
                try
                {
                    // Wait for all threads to be ready
                    barrier.SignalAndWait();

                    // Each thread adds downloads
                    for (int i = 0; i < downloadsPerThread; i++)
                    {
                        var url = $"https://www.youtube.com/watch?v=thread{threadId}_video{i}";
                        await queueManager.AddToQueueAsync(url);

                        // Occasionally perform queue operations
                        if (i % 5 == 0)
                        {
                            var stats = await queueManager.GetStatisticsAsync();
                            // Just access stats to ensure no concurrency issues
                            _ = stats.TotalItems;
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                }
            });
        }

        var stopwatch = Stopwatch.StartNew();
        await Task.WhenAll(tasks);
        stopwatch.Stop();

        var totalDownloads = threadCount * downloadsPerThread;
        var queueSize = queueManager.QueueItems.Count;

        _output.WriteLine($"Stress test completed in {stopwatch.ElapsedMilliseconds}ms");
        _output.WriteLine($"Total downloads added: {totalDownloads}");
        _output.WriteLine($"Final queue size: {queueSize}");
        _output.WriteLine($"Errors encountered: {errors.Count}");

        // Assertions
        Assert.Empty(errors);
        Assert.Equal(totalDownloads, queueSize);
        _output.WriteLine($"Successfully handled {totalDownloads} concurrent downloads from {threadCount} threads");
    }

    [Fact]
    public async Task Measure_QueueThroughput()
    {
        // Setup with in-memory database
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new MakeItOfflineDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var contextFactory = new TestDbContextFactory(options);

        var queueRepository = new DownloadQueueRepository(contextFactory);
        var videoRepository = new VideoRepository(contextFactory);

        var settings = new AppSettings
        {
            MaxConcurrentDownloads = 10,
            DownloadFolder = "/tmp/downloads"
        };

        // Use mock logger for DownloadService
        var mockLogger = new Mock<ILoggerService>();
        var downloadService = new DownloadService(settings, videoRepository, mockLogger.Object);
        var loggerService = new LoggerService();
        var throttleService = new DownloadThrottleService(settings, loggerService);
        var queueManager = new DownloadQueueManager(queueRepository, downloadService, loggerService, throttleService, settings);

        const int batchSize = 25;
        const int batches = 4;
        var throughputMetrics = new List<double>();

        for (int batch = 0; batch < batches; batch++)
        {
            var urls = new List<string>();
            for (int i = 0; i < batchSize; i++)
            {
                urls.Add($"https://www.youtube.com/watch?v=batch{batch}_video{i}");
            }

            var stopwatch = Stopwatch.StartNew();

            // Add all URLs concurrently
            var tasks = urls.Select(url => queueManager.AddToQueueAsync(url)).ToArray();
            await Task.WhenAll(tasks);

            stopwatch.Stop();

            var throughput = batchSize / (stopwatch.ElapsedMilliseconds / 1000.0);
            throughputMetrics.Add(throughput);

            _output.WriteLine($"Batch {batch + 1}: {batchSize} downloads in {stopwatch.ElapsedMilliseconds}ms ({throughput:F2} downloads/second)");
        }

        var averageThroughput = throughputMetrics.Average();
        _output.WriteLine($"Average throughput: {averageThroughput:F2} downloads/second");

        // Should handle at least 20 downloads per second (adjusted for realistic expectation)
        Assert.True(averageThroughput > 20,
            $"Average throughput {averageThroughput:F2} downloads/second is below target");
    }
}