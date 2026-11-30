using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class PlayerSubtitleTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", "Subtitles", Guid.NewGuid().ToString("N"));

    public PlayerSubtitleTests() => Directory.CreateDirectory(_folder);

    [Fact]
    public void FindSubtitleFiles_ShouldAttachOnlyThisVideosSubtitlesInAFolderOfArabicTitles()
    {
        var video = Touch("عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.webm");
        Touch("عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.ar.vtt");
        Touch("عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.ar.srt");
        Touch("عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.en.vtt");
        Touch("عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.info.json");
        Touch("سورة الملك I القارئ： يوسف فهد.ar.vtt");
        Touch("عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ الجزء الثاني.ar.vtt");

        var subtitles = VideoPlayerService.FindSubtitleFiles(video).Select(Path.GetFileName).ToList();

        subtitles.Should().Equal(
            "عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.ar.srt",
            "عرف الحبيب مكانه ｜ إلقاء： أسامة الواعظ.en.vtt");
    }

    [Fact]
    public void FindSubtitleFiles_ShouldAcceptASubtitleWithoutALanguage()
    {
        var video = Touch("Lecture.mp4");
        Touch("Lecture.srt");

        VideoPlayerService.FindSubtitleFiles(video).Select(Path.GetFileName).Should().Equal("Lecture.srt");
    }

    [Theory]
    [InlineData("Proton 3", "US-NY#829", "VPN: Proton 3 · US-NY#829")]
    [InlineData("Proton 3", null, "VPN: Proton 3")]
    [InlineData(VpnRoutes.Direct, "ignored", VpnRoutes.Direct)]
    public void DownloadCard_ShouldShowTheServerTheRouteIsUsing(string route, string? server, string expected)
    {
        new DownloadItem { ActiveVpnRoute = route, ActiveVpnServer = server }.VpnRouteDisplay.Should().Be(expected);
    }

    private string Touch(string name)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllText(path, "x");
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }
}
