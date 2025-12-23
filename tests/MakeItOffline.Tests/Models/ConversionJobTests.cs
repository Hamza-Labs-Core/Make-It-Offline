using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using Xunit;

namespace MakeItOffline.Tests.Models;

public class ConversionJobTests
{
    [Fact]
    public void ConversionJob_NewInstance_ShouldHaveDefaultValues()
    {
        // Act
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };

        // Assert
        job.Id.Should().NotBeEmpty();
        job.Status.Should().Be(ConversionStatus.Queued);
        job.Progress.Should().Be(0);
        job.QueuedAt.Should().NotBeNull();
        job.QueuedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        job.StartedAt.Should().BeNull();
        job.CompletedAt.Should().BeNull();
        job.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void ConversionJob_MarkStarted_ShouldUpdateStatusAndTimestamp()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };

        // Act
        job.MarkStarted();

        // Assert
        job.Status.Should().Be(ConversionStatus.Converting);
        job.StartedAt.Should().NotBeNull();
        job.StartedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        job.Progress.Should().Be(0);
    }

    [Fact]
    public void ConversionJob_MarkCompleted_ShouldUpdateStatusAndTimestamp()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };
        job.MarkStarted();

        // Act
        job.MarkCompleted();

        // Assert
        job.Status.Should().Be(ConversionStatus.Completed);
        job.CompletedAt.Should().NotBeNull();
        job.CompletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        job.Progress.Should().Be(100);
    }

    [Fact]
    public void ConversionJob_MarkFailed_ShouldUpdateStatusAndErrorMessage()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };
        job.MarkStarted();

        // Act
        job.MarkFailed("FFmpeg error: Invalid codec");

        // Assert
        job.Status.Should().Be(ConversionStatus.Failed);
        job.CompletedAt.Should().NotBeNull();
        job.CompletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        job.ErrorMessage.Should().Be("FFmpeg error: Invalid codec");
    }

    [Fact]
    public void ConversionJob_MarkCancelled_ShouldUpdateStatusAndTimestamp()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };
        job.MarkStarted();

        // Act
        job.MarkCancelled();

        // Assert
        job.Status.Should().Be(ConversionStatus.Cancelled);
        job.CompletedAt.Should().NotBeNull();
        job.CompletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void ConversionJob_UpdateProgress_ShouldUpdateProgressValue()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };

        // Act
        job.UpdateProgress(50.5);

        // Assert
        job.Progress.Should().Be(50.5);
    }

    [Fact]
    public void ConversionJob_UpdateProgress_WithNegativeValue_ShouldClampToZero()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };

        // Act
        job.UpdateProgress(-10);

        // Assert
        job.Progress.Should().Be(0);
    }

    [Fact]
    public void ConversionJob_UpdateProgress_WithValueOver100_ShouldClampTo100()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };

        // Act
        job.UpdateProgress(150);

        // Assert
        job.Progress.Should().Be(100);
    }

    [Fact]
    public void ConversionJob_Duration_BeforeStarted_ShouldBeNull()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };

        // Act
        var duration = job.Duration;

        // Assert
        duration.Should().BeNull();
    }

    [Fact]
    public void ConversionJob_Duration_BeforeCompleted_ShouldBeNull()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };
        job.MarkStarted();

        // Act
        var duration = job.Duration;

        // Assert
        duration.Should().BeNull();
    }

    [Fact]
    public void ConversionJob_Duration_AfterCompleted_ShouldReturnTimeSpan()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };
        job.MarkStarted();

        // Simulate some processing time
        Thread.Sleep(100);

        job.MarkCompleted();

        // Act
        var duration = job.Duration;

        // Assert
        duration.Should().NotBeNull();
        duration.Should().BeGreaterOrEqualTo(TimeSpan.FromMilliseconds(50));
    }

    [Fact]
    public void ConversionJob_Duration_AfterFailed_ShouldReturnTimeSpan()
    {
        // Arrange
        var job = new ConversionJob
        {
            InputPath = "input.mp4",
            OutputPath = "output.mp4",
            Preset = ConversionPreset.MP4_H264
        };
        job.MarkStarted();

        // Simulate some processing time
        Thread.Sleep(100);

        job.MarkFailed("Test error");

        // Act
        var duration = job.Duration;

        // Assert
        duration.Should().NotBeNull();
        duration.Should().BeGreaterOrEqualTo(TimeSpan.FromMilliseconds(50));
    }

    [Fact]
    public void ConversionJob_WithAllProperties_ShouldStoreCorrectly()
    {
        // Arrange & Act
        var job = new ConversionJob
        {
            VideoId = 123,
            InputPath = "/videos/input.mp4",
            OutputPath = "/videos/output.mp4",
            Preset = ConversionPreset.MP4_H265
        };

        // Assert
        job.VideoId.Should().Be(123);
        job.InputPath.Should().Be("/videos/input.mp4");
        job.OutputPath.Should().Be("/videos/output.mp4");
        job.Preset.Should().BeEquivalentTo(ConversionPreset.MP4_H265);
    }
}
