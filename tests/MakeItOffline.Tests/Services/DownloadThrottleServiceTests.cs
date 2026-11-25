using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Comprehensive unit tests for DownloadThrottleService
/// Tests concurrent download limits, per-domain throttling, and thread safety
/// </summary>
public class DownloadThrottleServiceTests
{
    private readonly ILoggerService _logger;
    private readonly AppSettings _settings;

    public DownloadThrottleServiceTests()
    {
        _logger = new LoggerService();
        _settings = new AppSettings
        {
            PerDomainConcurrentLimit = 2,
            DelayBetweenDownloadsMs = 100
        };
    }

    [Fact]
    public void Constructor_WithValidSettings_InitializesCorrectly()
    {
        // Arrange & Act
        var service = new DownloadThrottleService(_settings, _logger);

        // Assert
        Assert.Equal(2, service.PerDomainLimit);
        Assert.Equal(100, service.DelayBetweenDownloadsMs);
    }

    [Fact]
    public void Constructor_WithNullSettings_ThrowsArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.Throws<ArgumentNullException>(() => new DownloadThrottleService(null!, _logger));
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.Throws<ArgumentNullException>(() => new DownloadThrottleService(_settings, null!));
    }

    [Fact]
    public async Task TryAcquireSlotAsync_WithEmptyDomain_ThrowsArgumentException()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var queueId = Guid.NewGuid();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => service.TryAcquireSlotAsync("", queueId));
        await Assert.ThrowsAsync<ArgumentException>(() => service.TryAcquireSlotAsync(null!, queueId));
    }

    [Fact]
    public async Task TryAcquireSlotAsync_FirstRequest_ReturnsTrue()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var queueId = Guid.NewGuid();
        var domain = "youtube.com";

        // Act
        var result = await service.TryAcquireSlotAsync(domain, queueId);

        // Assert
        Assert.True(result);
        Assert.Equal(1, service.GetActiveDownloads(domain));
    }

    [Fact]
    public async Task TryAcquireSlotAsync_WithinLimit_ReturnsTrue()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        var queueId1 = Guid.NewGuid();
        var queueId2 = Guid.NewGuid();

        // Act
        var result1 = await service.TryAcquireSlotAsync(domain, queueId1);
        var result2 = await service.TryAcquireSlotAsync(domain, queueId2);

        // Assert
        Assert.True(result1);
        Assert.True(result2);
        Assert.Equal(2, service.GetActiveDownloads(domain));
    }

    [Fact]
    public async Task TryAcquireSlotAsync_ExceedingLimit_ReturnsFalse()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";

        // Act - Acquire up to limit
        var result1 = await service.TryAcquireSlotAsync(domain, Guid.NewGuid());
        var result2 = await service.TryAcquireSlotAsync(domain, Guid.NewGuid());

        // Act - Try to exceed limit
        var result3 = await service.TryAcquireSlotAsync(domain, Guid.NewGuid());

        // Assert
        Assert.True(result1);
        Assert.True(result2);
        Assert.False(result3);
        Assert.Equal(2, service.GetActiveDownloads(domain));
    }

    [Fact]
    public async Task TryAcquireSlotAsync_DifferentDomains_IndependentLimits()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain1 = "youtube.com";
        var domain2 = "vimeo.com";

        // Act - Max out domain1
        await service.TryAcquireSlotAsync(domain1, Guid.NewGuid());
        await service.TryAcquireSlotAsync(domain1, Guid.NewGuid());

        // Try domain2 (should succeed)
        var result = await service.TryAcquireSlotAsync(domain2, Guid.NewGuid());

        // Assert
        Assert.True(result);
        Assert.Equal(2, service.GetActiveDownloads(domain1));
        Assert.Equal(1, service.GetActiveDownloads(domain2));
    }

    [Fact]
    public async Task ReleaseSlotAsync_WithEmptyDomain_ThrowsArgumentException()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var queueId = Guid.NewGuid();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => service.ReleaseSlotAsync("", queueId));
        await Assert.ThrowsAsync<ArgumentException>(() => service.ReleaseSlotAsync(null!, queueId));
    }

    [Fact]
    public async Task ReleaseSlotAsync_AfterAcquire_DecreasesCount()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        var queueId = Guid.NewGuid();

        await service.TryAcquireSlotAsync(domain, queueId);

        // Act
        await service.ReleaseSlotAsync(domain, queueId);

        // Assert
        Assert.Equal(0, service.GetActiveDownloads(domain));
    }

    [Fact]
    public async Task ReleaseSlotAsync_MultipleTimes_HandlesGracefully()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        var queueId = Guid.NewGuid();

        await service.TryAcquireSlotAsync(domain, queueId);
        await service.ReleaseSlotAsync(domain, queueId);

        // Act - Release again (should not throw)
        await service.ReleaseSlotAsync(domain, queueId);

        // Assert
        Assert.Equal(0, service.GetActiveDownloads(domain));
    }

    [Fact]
    public async Task ReleaseSlotAsync_AllowsNewAcquire()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";

        // Fill up to limit
        var queueId1 = Guid.NewGuid();
        var queueId2 = Guid.NewGuid();
        await service.TryAcquireSlotAsync(domain, queueId1);
        await service.TryAcquireSlotAsync(domain, queueId2);

        // Verify limit reached
        var blocked = await service.TryAcquireSlotAsync(domain, Guid.NewGuid());
        Assert.False(blocked);

        // Act - Release one slot
        await service.ReleaseSlotAsync(domain, queueId1);

        // Try to acquire again
        var result = await service.TryAcquireSlotAsync(domain, Guid.NewGuid());

        // Assert
        Assert.True(result);
        Assert.Equal(2, service.GetActiveDownloads(domain));
    }

    [Fact]
    public void GetActiveDownloads_WithUnknownDomain_ReturnsZero()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);

        // Act
        var result = service.GetActiveDownloads("unknown.com");

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetActiveDownloads_WithEmptyDomain_ReturnsZero()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);

        // Act
        var result = service.GetActiveDownloads("");

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public async Task GetActiveDownloadDomains_WithNoActive_ReturnsEmpty()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);

        // Act
        var domains = service.GetActiveDownloadDomains();

        // Assert
        Assert.Empty(domains);
    }

    [Fact]
    public async Task GetActiveDownloadDomains_WithMultipleDomains_ReturnsAll()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        await service.TryAcquireSlotAsync("youtube.com", Guid.NewGuid());
        await service.TryAcquireSlotAsync("vimeo.com", Guid.NewGuid());

        // Act
        var domains = service.GetActiveDownloadDomains();

        // Assert
        Assert.Equal(2, domains.Count);
        Assert.Contains("youtube.com", domains);
        Assert.Contains("vimeo.com", domains);
    }

    [Fact]
    public async Task GetDomainStatistics_ReturnsCorrectCounts()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        await service.TryAcquireSlotAsync("youtube.com", Guid.NewGuid());
        await service.TryAcquireSlotAsync("youtube.com", Guid.NewGuid());
        await service.TryAcquireSlotAsync("vimeo.com", Guid.NewGuid());

        // Act
        var stats = service.GetDomainStatistics();

        // Assert
        Assert.Equal(2, stats.Count);
        Assert.Equal(2, stats["youtube.com"]);
        Assert.Equal(1, stats["vimeo.com"]);
    }

    [Fact]
    public async Task IsDomainAtLimit_BelowLimit_ReturnsFalse()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        await service.TryAcquireSlotAsync(domain, Guid.NewGuid());

        // Act
        var result = service.IsDomainAtLimit(domain);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task IsDomainAtLimit_AtLimit_ReturnsTrue()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        await service.TryAcquireSlotAsync(domain, Guid.NewGuid());
        await service.TryAcquireSlotAsync(domain, Guid.NewGuid());

        // Act
        var result = service.IsDomainAtLimit(domain);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task IsDomainAtLimit_WithEmptyDomain_ReturnsFalse()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);

        // Act
        var result = service.IsDomainAtLimit("");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task TryAcquireSlotAsync_EnforcesDelay()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        var stopwatch = Stopwatch.StartNew();

        // Act - First acquire (no delay)
        await service.TryAcquireSlotAsync(domain, Guid.NewGuid());
        var firstTime = stopwatch.ElapsedMilliseconds;

        // Second acquire (should delay)
        await service.TryAcquireSlotAsync(domain, Guid.NewGuid());
        var secondTime = stopwatch.ElapsedMilliseconds;

        stopwatch.Stop();

        // Assert - Second acquire should take at least DelayBetweenDownloadsMs longer
        // The delay begins during the first acquire, and timers can be a little early
        const int timerToleranceMs = 20;
        var timeDifference = secondTime - firstTime;
        Assert.True(timeDifference >= _settings.DelayBetweenDownloadsMs - timerToleranceMs,
            $"Expected delay of about {_settings.DelayBetweenDownloadsMs}ms, but got {timeDifference}ms");
    }

    [Fact]
    public async Task ConcurrentAcquire_ThreadSafe()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        var tasks = new List<Task<bool>>();

        // Act - Try to acquire 10 slots concurrently (limit is 2)
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(service.TryAcquireSlotAsync(domain, Guid.NewGuid()));
        }

        var results = await Task.WhenAll(tasks);

        // Assert - Exactly 2 should succeed
        var successCount = results.Count(r => r);
        Assert.Equal(2, successCount);
        Assert.Equal(2, service.GetActiveDownloads(domain));
    }

    [Fact]
    public async Task AcquireAndRelease_Cycle_MaintainsConsistency()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domain = "youtube.com";
        var iterations = 100;

        // Act - Acquire and release repeatedly
        for (int i = 0; i < iterations; i++)
        {
            var queueId = Guid.NewGuid();
            var acquired = await service.TryAcquireSlotAsync(domain, queueId);
            Assert.True(acquired);

            await service.ReleaseSlotAsync(domain, queueId);
        }

        // Assert - Should be back to zero
        Assert.Equal(0, service.GetActiveDownloads(domain));
        Assert.Empty(service.GetActiveDownloadDomains());
    }

    [Fact]
    public async Task MultipleDomainsUnderLoad_MaintainsIndependence()
    {
        // Arrange
        var service = new DownloadThrottleService(_settings, _logger);
        var domains = new[] { "youtube.com", "vimeo.com", "dailymotion.com" };
        var tasks = new List<Task>();

        // Act - Stress test with multiple domains
        foreach (var domain in domains)
        {
            for (int i = 0; i < 5; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    var queueId = Guid.NewGuid();
                    var acquired = await service.TryAcquireSlotAsync(domain, queueId);
                    if (acquired)
                    {
                        await Task.Delay(50);
                        await service.ReleaseSlotAsync(domain, queueId);
                    }
                }));
            }
        }

        await Task.WhenAll(tasks);

        // Assert - All slots should be released
        foreach (var domain in domains)
        {
            Assert.Equal(0, service.GetActiveDownloads(domain));
        }
    }
}
