using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Helpers;
using Moq;
using Xunit;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// SponsorBlock: sponsor segments are marked as chapters or cut out on download, as chosen in Settings.
/// </summary>
public sealed class DownloadSponsorBlockTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", "SponsorBlock", Guid.NewGuid().ToString("N"));
    private readonly string _ffmpeg;
    private readonly Mock<ILoggerService> _logger = new();

    public DownloadSponsorBlockTests()
    {
        Directory.CreateDirectory(_folder);
        _ffmpeg = Path.Combine(_folder, OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg");
        File.WriteAllBytes(_ffmpeg, [0]);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private AppSettings Settings(SponsorBlockMode mode)
    {
        var settings = new AppSettings { DownloadFolder = _folder, FFmpegPath = _ffmpeg };
        settings.Download.SponsorBlockMode = mode;
        settings.Download.DownloadDubs = false;
        return settings;
    }

    private async Task<string> MainOptionsAsync(AppSettings settings, DownloadProfile? profile = null)
    {
        var runner = new FakeYtDlpRunner { DownloadHandler = SucceedWithFile("Video.mp4") };
        var item = new DownloadItem { Url = "https://www.youtube.com/watch?v=abc", VpnRoute = VpnRoutes.Direct };
        await CreateService(settings, runner).DownloadVideoAsync(item, profile);
        return runner.DownloadCalls.First().Options!.ToString();
    }

    [Fact]
    public void Defaults_ShouldBeOffWithSponsorSelfPromotionAndInteractionReminders()
    {
        var settings = new DownloadSettings();

        settings.SponsorBlockMode.Should().Be(SponsorBlockMode.Off);
        settings.SponsorBlockCategories.Should().Equal("sponsor", "selfpromo", "interaction");
        settings.SponsorBlockApiUrl.Should().BeNull();
    }

    [Fact]
    public async Task Off_ShouldAddNoSponsorBlockOptions()
    {
        (await MainOptionsAsync(Settings(SponsorBlockMode.Off))).Should().NotContain("--sponsorblock");
    }

    [Theory]
    [InlineData(SponsorBlockMode.Mark, "--sponsorblock-mark")]
    [InlineData(SponsorBlockMode.Remove, "--sponsorblock-remove")]
    public async Task EachMode_ShouldAskYtDlpForItWithTheCategoriesJoinedByCommas(SponsorBlockMode mode, string option)
    {
        var options = await MainOptionsAsync(Settings(mode));

        options.Should().Contain($"{option} \"sponsor,selfpromo,interaction\"");
        options.Should().NotContain("--sponsorblock-api");
    }

    [Fact]
    public async Task Categories_ShouldKeepTheirOrderAndDropUnknownOnes()
    {
        var settings = Settings(SponsorBlockMode.Remove);
        settings.Download.SponsorBlockCategories = ["outro", "nonsense", "sponsor", "music_offtopic", "sponsor"];

        (await MainOptionsAsync(settings)).Should().Contain("--sponsorblock-remove \"sponsor,outro,music_offtopic\"");
    }

    [Fact]
    public async Task NoCategoryTicked_ShouldAddNothing()
    {
        var settings = Settings(SponsorBlockMode.Mark);
        settings.Download.SponsorBlockCategories = [];

        (await MainOptionsAsync(settings)).Should().NotContain("--sponsorblock");
    }

    [Fact]
    public async Task ApiUrl_ShouldBePassedOn()
    {
        var settings = Settings(SponsorBlockMode.Mark);
        settings.Download.SponsorBlockApiUrl = " https://sponsor.example.org ";

        (await MainOptionsAsync(settings)).Should().Contain("--sponsorblock-api \"https://sponsor.example.org\"");
    }

    [Fact]
    public void DubOptions_ShouldNeverAskForSponsorBlock()
    {
        var main = new OptionSet();
        main.AddCustomOption("--sponsorblock-remove", "sponsor");

        DownloadService.BuildDubOptions(main, "es", "Video.es.%(ext)s").ToString().Should().NotContain("sponsorblock");
    }

    [Fact]
    public async Task ProfileWithItsOwnSponsorBlockArguments_ShouldWinWithoutRepeats()
    {
        var settings = Settings(SponsorBlockMode.Remove);
        var profile = new DownloadProfile { Id = 7, Name = "Chapters", CustomArguments = "--sponsorblock-mark all --embed-chapters" };

        var options = await MainOptionsAsync(settings, profile);

        options.Should().Contain("--sponsorblock-mark \"all\"");
        options.Should().NotContain("--sponsorblock-remove");
        options.Split("--sponsorblock-mark").Length.Should().Be(2, "it is asked for once");
    }

    [Theory]
    [InlineData(SponsorBlockMode.Off, SponsorBlockMode.Remove, "--sponsorblock-remove")]
    [InlineData(SponsorBlockMode.Remove, SponsorBlockMode.Mark, "--sponsorblock-mark")]
    public async Task ProfileChoice_ShouldBeatTheSettingWithTheSettingsCategories(SponsorBlockMode setting, SponsorBlockMode chosen, string option)
    {
        var settings = Settings(setting);
        settings.Download.SponsorBlockCategories = ["sponsor", "intro"];
        var profile = new DownloadProfile { Name = "Podcasts", SponsorBlockMode = chosen };

        var options = await MainOptionsAsync(settings, profile);

        options.Should().Contain($"{option} \"sponsor,intro\"");
        options.Split("--sponsorblock-").Should().HaveCount(2, "only one SponsorBlock option is sent");
    }

    [Fact]
    public async Task ProfileChoiceOff_ShouldTurnSponsorBlockOffForItsVideos()
    {
        var profile = new DownloadProfile { Name = "Music", SponsorBlockMode = SponsorBlockMode.Off };

        (await MainOptionsAsync(Settings(SponsorBlockMode.Remove), profile)).Should().NotContain("--sponsorblock");
    }

    [Fact]
    public async Task ProfileWithoutAChoice_ShouldFollowTheSetting()
    {
        var profile = new DownloadProfile { Name = "Plain" };

        (await MainOptionsAsync(Settings(SponsorBlockMode.Mark), profile))
            .Should().Contain("--sponsorblock-mark \"sponsor,selfpromo,interaction\"");
    }

    [Fact]
    public async Task MissingFFmpeg_ShouldDownloadWithoutSponsorBlockAndWarn()
    {
        var settings = Settings(SponsorBlockMode.Remove);
        settings.FFmpegPath = Path.Combine(_folder, "missing", "ffmpeg.exe");

        var options = await MainOptionsAsync(settings);

        options.Should().NotContain("--sponsorblock");
        _logger.Verify(l => l.LogWarning(It.Is<string>(m => m.Contains("SponsorBlock skipped")), It.IsAny<object[]>()), Times.AtLeastOnce);
    }

    [Theory]
    [InlineData("ffmpeg-that-does-not-exist-anywhere", false)]
    [InlineData("", false)]
    public void IsToolAvailable_ShouldLookOnThePathForABareName(string name, bool expected)
    {
        DownloadService.IsToolAvailable(name).Should().Be(expected);
    }

    [Fact]
    public void IsToolAvailable_ShouldAcceptAFileOrAFolder()
    {
        DownloadService.IsToolAvailable(_ffmpeg).Should().BeTrue();
        DownloadService.IsToolAvailable(_folder).Should().BeTrue("yt-dlp also takes the folder FFmpeg is in");
    }

    [Fact]
    public void OldYtDlp_RejectingAnOption_ShouldPointToUpdateYtDlp()
    {
        string[] output = ["Usage: yt-dlp [OPTIONS] URL [URL...]", "", "yt-dlp: error: no such option: --sponsorblock-remove"];

        DownloadService.ParseYtDlpError(output).Should().Be(YtDlpErrorType.OutdatedYtDlp);
        DownloadService.IsRetryableError(YtDlpErrorType.OutdatedYtDlp).Should().BeFalse();
        ErrorMessageProvider.DescribeYtDlpFailure(YtDlpErrorType.OutdatedYtDlp, "yt-dlp: error: no such option: --sponsorblock-remove")
            .Should().Contain("Update yt-dlp").And.Contain("no such option");
    }

    [Fact]
    public async Task OldYtDlp_ShouldFailTheDownloadWithTheUpdateHint()
    {
        var runner = new FakeYtDlpRunner
        {
            DownloadHandler = (_, _, _, _, _) => Task.FromResult(new RunResult<string>(false,
                ["Usage: yt-dlp [OPTIONS] URL [URL...]", "yt-dlp: error: no such option: --sponsorblock-mark"], null!))
        };
        var item = new DownloadItem { Url = "https://www.youtube.com/watch?v=abc", VpnRoute = VpnRoutes.Direct };

        await CreateService(Settings(SponsorBlockMode.Mark), runner).DownloadVideoAsync(item);

        item.ErrorType.Should().Be(YtDlpErrorType.OutdatedYtDlp);
        item.ErrorMessage.Should().Contain("Update yt-dlp");
    }

    private Func<string, IProgress<DownloadProgress>?, IProgress<string>?, CancellationToken, OptionSet?, Task<RunResult<string>>> SucceedWithFile(string name) =>
        (_, _, _, _, _) =>
        {
            var path = Path.Combine(_folder, name);
            File.WriteAllBytes(path, new byte[16]);
            return Task.FromResult(new RunResult<string>(true, [], path));
        };

    private DownloadService CreateService(AppSettings settings, FakeYtDlpRunner runner)
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(repository => repository.AddAsync(It.IsAny<Video>())).ReturnsAsync((Video video) => { video.Id = 1; return video; });
        videos.Setup(repository => repository.UpdateAsync(It.IsAny<Video>())).ReturnsAsync((Video video) => video);
        return new DownloadService(settings, videos.Object, _logger.Object, null, runner, null);
    }
}
