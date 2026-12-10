using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Tests.Services;

public class DownloadSectionParserTests
{
    [Fact]
    public void TryBuild_WhenBothEmpty_ReturnsNullSectionWithoutError()
    {
        var ok = DownloadSectionParser.TryBuild("", "   ", out var section, out var error);

        ok.Should().BeTrue();
        section.Should().BeNull();
        error.Should().BeNull();
    }

    [Theory]
    [InlineData("0:30", "2:15", "*0:30-2:15")]
    [InlineData("00:01:00", "00:05:30", "*00:01:00-00:05:30")]
    [InlineData("1:20", "", "*1:20-inf")]
    [InlineData("", "3:45", "*0:00-3:45")]
    [InlineData("10", "90", "*10-90")]
    [InlineData("0:12.5", "0:45.25", "*0:12.5-0:45.25")]
    public void TryBuild_ValidRanges_ProducesExpectedYtDlpSection(string start, string end, string expected)
    {
        var ok = DownloadSectionParser.TryBuild(start, end, out var section, out var error);

        ok.Should().BeTrue();
        section.Should().Be(expected);
        error.Should().BeNull();
    }

    [Theory]
    [InlineData("3:00", "1:00")]
    [InlineData("1:00", "1:00")]
    [InlineData("bad", "2:00")]
    [InlineData("0:10", "0:99")]
    [InlineData("0:10;rm -rf /", "1:00")]
    public void TryBuild_InvalidRanges_ReturnsFalseWithMessage(string start, string end)
    {
        var ok = DownloadSectionParser.TryBuild(start, end, out var section, out var error);

        ok.Should().BeFalse();
        section.Should().BeNull();
        error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ApplyDownloadSections_AddsCustomOptionOnlyWhenSet()
    {
        var emptyOpts = new OptionSet();
        DownloadSectionParser.TryBuild("", "", out var none, out _);
        DownloadService.ApplyDownloadSections(emptyOpts, none);
        emptyOpts.ToString().Should().NotContain("--download-sections");

        var clipOpts = new OptionSet();
        DownloadService.ApplyDownloadSections(clipOpts, "*0:30-2:15");
        clipOpts.ToString().Should().Contain("--download-sections").And.Contain("*0:30-2:15");

        var item = new DownloadItem { Url = "https://youtube.com/watch?v=clip1", DownloadSections = "*0:30-2:15" };
        item.ClipDisplay.Should().Be("Clip: 0:30-2:15");
    }
}
