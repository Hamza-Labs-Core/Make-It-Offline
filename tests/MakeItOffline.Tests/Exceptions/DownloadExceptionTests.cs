using System;
using MakeItOffline.Avalonia.Exceptions;
using Xunit;

namespace MakeItOffline.Tests.Exceptions;

public class DownloadExceptionTests
{
    [Fact]
    public void NetworkError_ShouldCreateRetryableException()
    {
        // Arrange
        var url = "https://example.com/video";
        var innerEx = new Exception("Connection failed");

        // Act
        var exception = DownloadException.NetworkError(url, innerEx);

        // Assert
        Assert.True(exception.IsRetryable);
        Assert.Equal(url, exception.Url);
        Assert.Equal(DownloadErrorType.NetworkError, exception.ErrorType);
        Assert.Contains("connect", exception.UserMessage.ToLower());
        Assert.Same(innerEx, exception.InnerException);
    }

    [Fact]
    public void VideoUnavailable_ShouldCreateNonRetryableException()
    {
        // Arrange
        var url = "https://example.com/video";

        // Act
        var exception = DownloadException.VideoUnavailable(url);

        // Assert
        Assert.False(exception.IsRetryable);
        Assert.Equal(url, exception.Url);
        Assert.Equal(DownloadErrorType.VideoUnavailable, exception.ErrorType);
        Assert.Contains("no longer available", exception.UserMessage.ToLower());
    }

    [Fact]
    public void InsufficientDiskSpace_ShouldFormatBytes()
    {
        // Arrange
        var url = "https://example.com/video";
        var requiredBytes = 1_073_741_824L; // 1 GB

        // Act
        var exception = DownloadException.InsufficientDiskSpace(url, requiredBytes);

        // Assert
        Assert.False(exception.IsRetryable);
        Assert.Contains("GB", exception.UserMessage);
        Assert.Contains("1", exception.UserMessage);
    }

    [Fact]
    public void RateLimited_ShouldIncludeRetryTime()
    {
        // Arrange
        var url = "https://example.com/video";
        var retryAfter = TimeSpan.FromMinutes(5);

        // Act
        var exception = DownloadException.RateLimited(url, retryAfter);

        // Assert
        Assert.True(exception.IsRetryable);
        Assert.Contains("5", exception.UserMessage);
        Assert.Contains("minutes", exception.UserMessage.ToLower());
    }

    [Fact]
    public void ErrorCode_ShouldIncludeErrorType()
    {
        // Arrange
        var url = "https://example.com/video";

        // Act
        var exception = DownloadException.NetworkError(url);

        // Assert
        Assert.Equal("DOWNLOAD_NetworkError", exception.ErrorCode);
    }
}
