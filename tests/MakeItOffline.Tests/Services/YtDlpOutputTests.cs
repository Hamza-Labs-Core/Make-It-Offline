using System;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class YtDlpOutputTests
{
    [Theory]
    [InlineData("614.40KiB", 629145L)]
    [InlineData("1.5MiB/s", 1572864L)]
    [InlineData("~ 2GiB", 2147483648L)]
    [InlineData("3MB", 3000000L)]
    [InlineData("12B", 12L)]
    [InlineData("Unknown", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ParseSize_ShouldReadSizesAndSpeeds(string? text, long? expected)
    {
        YtDlpOutput.ParseSize(text).Should().Be(expected);
    }

    [Theory]
    [InlineData("00:12", 12)]
    [InlineData("1:02:03", 3723)]
    [InlineData("Unknown", null)]
    [InlineData(null, null)]
    public void ParseTime_ShouldReadTimes(string? text, int? seconds)
    {
        YtDlpOutput.ParseTime(text).Should().Be(seconds == null ? null : TimeSpan.FromSeconds(seconds.Value));
    }

    [Fact]
    public void GetErrors_ShouldLeaveOutWarnings()
    {
        YtDlpOutput.GetErrors(["WARNING: a", "ERROR: b", "c"]).Should().Equal("ERROR: b");
        YtDlpOutput.GetErrors(["a", "b"]).Should().Equal("a", "b");
        YtDlpOutput.GetErrors(null).Should().BeEmpty();
    }
}
