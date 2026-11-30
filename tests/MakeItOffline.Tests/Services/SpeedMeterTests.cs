using System;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// The speed of a download is what arrived in the last seconds, so the speeds of all downloads add up to the total.
/// </summary>
public sealed class SpeedMeterTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private const long Size = 100_000_000;

    [Fact]
    public void Speed_ShouldBeTheBytesReceivedRecently()
    {
        var meter = new SpeedMeter();
        meter.Report(0.00, Size, Start);
        meter.Report(0.01, Size, Start.AddSeconds(1));
        meter.Report(0.02, Size, Start.AddSeconds(2));

        meter.BytesPerSecond(Start.AddSeconds(2)).Should().BeApproximately(1_000_000, 1);
    }

    [Fact]
    public void Speed_ShouldFollowTheCurrentRateNotTheAverageSinceTheStart()
    {
        var meter = new SpeedMeter();
        meter.Report(0.0, Size, Start);
        meter.Report(0.5, Size, Start.AddSeconds(1)); // a fast first burst
        for (var second = 2; second <= 10; second++)
            meter.Report(0.5 + 0.001 * (second - 1), Size, Start.AddSeconds(second)); // then 100 KB/s

        meter.BytesPerSecond(Start.AddSeconds(10)).Should().BeApproximately(100_000, 1);
    }

    [Fact]
    public void Speed_ShouldFallToZeroWhenNothingArrives()
    {
        var meter = new SpeedMeter();
        meter.Report(0.00, Size, Start);
        meter.Report(0.10, Size, Start.AddSeconds(1));

        meter.BytesPerSecond(Start.AddSeconds(30)).Should().Be(0);
    }

    [Fact]
    public void NextFile_ShouldNotCountAsNegativeOrDoubleBytes()
    {
        var meter = new SpeedMeter();
        meter.Report(0.00, Size, Start);
        meter.Report(0.99, Size, Start.AddSeconds(1));
        // The video is done, the audio starts at 0 %
        meter.Report(0.00, 10_000_000, Start.AddSeconds(1.5));
        meter.Report(0.10, 10_000_000, Start.AddSeconds(2));

        // 99 MB + 1 MB in two seconds
        meter.BytesPerSecond(Start.AddSeconds(2)).Should().BeApproximately(50_000_000, 1);
    }

    [Fact]
    public void ChangingSizeEstimate_ShouldCountOnlyTheNewProgress()
    {
        var meter = new SpeedMeter();
        meter.Report(0.10, 100_000_000, Start);
        // Fragmented downloads refine their "~" size as they go
        meter.Report(0.11, 110_000_000, Start.AddSeconds(1));

        meter.BytesPerSecond(Start.AddSeconds(1)).Should().BeApproximately(1_100_000, 1);
    }

    [Fact]
    public void Remaining_ShouldUseTheMeasuredSpeed()
    {
        var meter = new SpeedMeter();
        meter.Report(0.00, Size, Start);
        meter.Report(0.01, Size, Start.AddSeconds(1));

        SpeedMeter.Remaining(0.01, Size, 1_000_000).Should().Be(TimeSpan.FromSeconds(99));
        SpeedMeter.Remaining(0.01, Size, 0).Should().BeNull();
    }

    [Fact]
    public void StoppedDownload_ShouldShowNoSpeed()
    {
        var item = new DownloadItem { Status = DownloadStatus.Downloading, DownloadSpeedBytesPerSecond = 5_000_000, EstimatedTimeRemaining = TimeSpan.FromSeconds(9) };

        item.Status = DownloadStatus.Paused;

        item.DownloadSpeedBytesPerSecond.Should().Be(0);
        item.EstimatedTimeRemaining.Should().BeNull();
    }
}
