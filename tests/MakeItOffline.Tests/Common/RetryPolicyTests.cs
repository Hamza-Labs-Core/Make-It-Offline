using System;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Common;
using MakeItOffline.Avalonia.Exceptions;
using Xunit;

namespace MakeItOffline.Tests.Common;

public class RetryPolicyTests
{
    [Fact]
    public async Task ExecuteAsync_ShouldSucceedOnFirstAttempt()
    {
        // Arrange
        var policy = new RetryPolicy(maxRetries: 3);
        var attemptCount = 0;

        // Act
        var result = await policy.ExecuteAsync(async () =>
        {
            attemptCount++;
            await Task.Delay(10);
            return "Success";
        });

        // Assert
        Assert.Equal("Success", result);
        Assert.Equal(1, attemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRetryOnRetryableException()
    {
        // Arrange
        var policy = new RetryPolicy(
            maxRetries: 3,
            initialDelay: TimeSpan.FromMilliseconds(10));
        var attemptCount = 0;

        // Act
        var result = await policy.ExecuteAsync(async () =>
        {
            attemptCount++;
            await Task.Delay(10);

            if (attemptCount < 3)
                throw DownloadException.NetworkError("https://test.com");

            return "Success";
        });

        // Assert
        Assert.Equal("Success", result);
        Assert.Equal(3, attemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldNotRetryNonRetryableException()
    {
        // Arrange
        var policy = new RetryPolicy(maxRetries: 3);
        var attemptCount = 0;

        // Act & Assert
        await Assert.ThrowsAsync<DownloadException>(async () =>
        {
            await policy.ExecuteAsync<string>(async () =>
            {
                attemptCount++;
                await Task.Delay(10);
                throw DownloadException.VideoUnavailable("https://test.com");
            });
        });

        Assert.Equal(1, attemptCount);
    }

    [Fact]
    public async Task ExecuteWithResultAsync_ShouldSucceedOnFirstAttempt()
    {
        // Arrange
        var policy = new RetryPolicy(maxRetries: 3);
        var attemptCount = 0;

        // Act
        var result = await policy.ExecuteWithResultAsync(async () =>
        {
            attemptCount++;
            await Task.Delay(10);
            return Result<string>.Success("Success");
        });

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("Success", result.Value);
        Assert.Equal(1, attemptCount);
    }

    [Fact]
    public async Task ExecuteWithResultAsync_ShouldRetryOnRetryableFailure()
    {
        // Arrange
        var policy = new RetryPolicy(
            maxRetries: 3,
            initialDelay: TimeSpan.FromMilliseconds(10));
        var attemptCount = 0;

        // Act
        var result = await policy.ExecuteWithResultAsync(async () =>
        {
            attemptCount++;
            await Task.Delay(10);

            if (attemptCount < 3)
                return Result<string>.Failure(
                    DownloadException.NetworkError("https://test.com"));

            return Result<string>.Success("Success");
        });

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("Success", result.Value);
        Assert.Equal(3, attemptCount);
    }

    [Fact]
    public async Task ExecuteWithResultAsync_ShouldNotRetryNonRetryableFailure()
    {
        // Arrange
        var policy = new RetryPolicy(maxRetries: 3);
        var attemptCount = 0;

        // Act
        var result = await policy.ExecuteWithResultAsync(async () =>
        {
            attemptCount++;
            await Task.Delay(10);
            return Result<string>.Failure(
                DownloadException.VideoUnavailable("https://test.com"));
        });

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(1, attemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldApplyExponentialBackoff()
    {
        // Arrange
        var policy = new RetryPolicy(
            maxRetries: 3,
            initialDelay: TimeSpan.FromMilliseconds(100),
            backoffMultiplier: 2.0);
        var attemptCount = 0;
        var startTime = DateTime.UtcNow;

        // Act
        await Assert.ThrowsAsync<DownloadException>(async () =>
        {
            await policy.ExecuteAsync<string>(async () =>
            {
                attemptCount++;
                await Task.Delay(10);
                throw DownloadException.NetworkError("https://test.com");
            });
        });

        var elapsed = DateTime.UtcNow - startTime;

        // Assert
        Assert.Equal(3, attemptCount);
        // Should have delays: 100ms + 200ms = 300ms minimum
        Assert.True(elapsed.TotalMilliseconds >= 300, $"Expected >= 300ms, got {elapsed.TotalMilliseconds}ms");
    }
}
