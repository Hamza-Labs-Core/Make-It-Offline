using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class FormatListingServiceTests
{
    private const string SampleYtDlpOutput = """
        [youtube] Extracting URL: https://www.youtube.com/watch?v=dQw4w9WgXcQ
        [youtube] dQw4w9WgXcQ: Downloading webpage
        [info] Available formats for dQw4w9WgXcQ:
        ID  EXT   RESOLUTION FPS CH │   FILESIZE   TBR PROTO │ VCODEC        VBR ACODEC      ABR ASR MORE INFO
        ──────────────────────────────────────────────────────────────────────────────────────────────────────
        sb2 mhtml 48x27        0    │                mhtml │ images                                storyboard
        140 m4a   audio only      2 │    3.28MiB  129k https │ audio only        mp4a.40.2  129k 44k medium, m4a_dash
        251 webm  audio only      2 │    3.44MiB  135k https │ audio only        opus       135k 48k medium, webm_dash
        137 mp4   1920x1080   25    │   45.12MiB 1776k https │ avc1.640028 1776k video only          1080p, mp4_dash
        313 webm  3840x2160   25    │  180.50MiB 7105k https │ vp9         7105k video only          2160p, webm_dash
        22  mp4   1280x720    25  2 │   18.40MiB  724k https │ avc1.64001F  724k mp4a.40.2   96k 44k 720p
        """;

    [Fact]
    public void ParseFormatTable_ExtractsVideoAndAudioFormatsAndSkipsStoryboards()
    {
        var formats = FormatListingService.ParseFormatTable(SampleYtDlpOutput);

        formats.Should().HaveCount(5);
        formats.Should().NotContain(f => f.FormatId == "sb2");

        var mp41080 = formats.Should().ContainSingle(f => f.FormatId == "137").Subject;
        mp41080.Extension.Should().Be("mp4");
        mp41080.Resolution.Should().Be("1920x1080");
        mp41080.Summary.Should().Contain("137").And.Contain("mp4").And.Contain("1920x1080");

        var opus = formats.Should().ContainSingle(f => f.FormatId == "251").Subject;
        opus.Extension.Should().Be("webm");
        opus.Resolution.Should().Be("audio only");
    }

    [Fact]
    public void ParseFormatTable_EmptyOrHeaderOnly_ReturnsEmpty()
    {
        FormatListingService.ParseFormatTable(string.Empty).Should().BeEmpty();
        FormatListingService.ParseFormatTable("ERROR: Video unavailable").Should().BeEmpty();
    }
}
