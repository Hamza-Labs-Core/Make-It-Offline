using System;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class BackgroundPollingServiceTests : IDisposable
{
    private readonly Mock<ISubscriptionService> _mockSubscriptionService;
    private readonly AppSettings _settings;
    private readonly BackgroundPollingService _service;

    public BackgroundPollingServiceTests()
    {
        _mockSubscriptionService = new Mock<ISubscriptionService>();
        _settings = new AppSettings
        {
            SubscriptionPollingIntervalMinutes = 1 // Short interval for testing
        };
        _service = new BackgroundPollingService(_mockSubscriptionService.Object, _settings);
    }

    public void Dispose()
    {
        _service?.Dispose();
    }

    [Fact]
    public void Constructor_ShouldInitializeService()
    {
        // Arrange & Act
        using var service = new BackgroundPollingService(_mockSubscriptionService.Object, _settings);

        // Assert
        service.Should().NotBeNull();
        service.GetPollingIntervalMinutes().Should().Be(1);
    }

    [Fact]
    public void GetPollingIntervalMinutes_ShouldReturnConfiguredInterval()
    {
        // Act
        var interval = _service.GetPollingIntervalMinutes();

        // Assert
        interval.Should().Be(1);
    }

    [Fact]
    public void UpdatePollingInterval_ShouldUpdateInterval()
    {
        // Arrange
        var newInterval = 60;

        // Act
        _service.UpdatePollingInterval(newInterval);

        // Assert
        _service.GetPollingIntervalMinutes().Should().Be(newInterval);
    }

    [Fact]
    public async Task CheckAllSubscriptionsAsync_ShouldCallSubscriptionService()
    {
        // Arrange
        _mockSubscriptionService
            .Setup(s => s.CheckAllSubscriptionsForNewVideosAsync())
            .ReturnsAsync(Array.Empty<MakeItOffline.Avalonia.Models.Data.Video>());

        // Act
        await _service.CheckAllSubscriptionsAsync();

        // Assert
        _mockSubscriptionService.Verify(
            s => s.CheckAllSubscriptionsForNewVideosAsync(),
            Times.Once);
    }

    [Fact]
    public void Start_ShouldStartService()
    {
        // Act
        _service.Start();

        // Assert
        // Service should be running (no exception)
        // Note: In a real scenario, we'd verify the timer is active
        // For now, we just ensure it doesn't throw
    }

    [Fact]
    public void Stop_ShouldStopService()
    {
        // Arrange
        _service.Start();

        // Act
        _service.Stop();

        // Assert
        // Service should be stopped (no exception)
    }

    [Fact]
    public void Start_WhenAlreadyRunning_ShouldNotStartAgain()
    {
        // Arrange
        _service.Start();

        // Act
        _service.Start(); // Try starting again

        // Assert
        // Should not throw or cause issues
    }

    [Fact]
    public void Dispose_ShouldStopService()
    {
        // Arrange
        _service.Start();

        // Act
        _service.Dispose();

        // Assert
        // Should be disposed without exception
    }

    [Fact]
    public async Task CheckAllSubscriptionsAsync_WhenServiceThrows_ShouldRethrow()
    {
        // Arrange
        _mockSubscriptionService
            .Setup(s => s.CheckAllSubscriptionsForNewVideosAsync())
            .ThrowsAsync(new Exception("Test error"));

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(
            async () => await _service.CheckAllSubscriptionsAsync());
    }
}
