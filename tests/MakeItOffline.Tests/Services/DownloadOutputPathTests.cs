using System.IO;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using Xunit;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Where downloads are saved: a channel's own folder (Tartube imports keep their folders), then a playlist's
/// folder, then a channel-named subfolder of the app's download folder.
/// </summary>
public sealed class DownloadOutputPathTests
{
    private static readonly string AppFolder = Path.Combine(Path.GetTempPath(), "mio-downloads");
    private static readonly string Template = Path.Combine(AppFolder, "%(title)s.%(ext)s");
    private static readonly string TartubeChannel = Path.Combine(Path.GetTempPath(), "Youtube", "AntiShubohat");
    private static readonly string TartubePlaylist = Path.Combine(Path.GetTempPath(), "Youtube", "Lectures");

    [Fact]
    public void ChannelWithItsOwnFolder_ShouldDownloadThereInsteadOfTheAppFolder()
    {
        DownloadService.OrganizeOutputPath(Template, AppFolder, "AntiShubohat", TartubeChannel, TartubePlaylist)
            .Should().Be(Path.Combine(TartubeChannel, "%(title)s.%(ext)s"));
    }

    [Fact]
    public void VideoWithoutAChannelFolder_ShouldUseItsPlaylistFolder()
    {
        DownloadService.OrganizeOutputPath(Template, AppFolder, "Some Channel", null, TartubePlaylist)
            .Should().Be(Path.Combine(TartubePlaylist, "%(title)s.%(ext)s"));
    }

    [Fact]
    public void ChannelWithoutAFolder_ShouldFallBackToAChannelSubfolderOfTheAppFolder()
    {
        DownloadService.OrganizeOutputPath(Template, AppFolder, "Chan: nel?", null, null)
            .Should().Be(Path.Combine(AppFolder, "Chan_ nel_", "%(title)s.%(ext)s"));
    }

    [Fact]
    public void VideoWithoutChannelOrPlaylist_ShouldKeepTheAppFolder()
    {
        DownloadService.OrganizeOutputPath(Template, AppFolder, null, null, null).Should().Be(Template);
    }

    [Fact]
    public void ProfileFileNameTemplate_ShouldStillGoIntoTheChannelsFolder()
    {
        var template = Path.Combine(AppFolder, "%(uploader)s - %(title)s.%(ext)s");

        DownloadService.OrganizeOutputPath(template, AppFolder, "AntiShubohat", TartubeChannel, null)
            .Should().Be(Path.Combine(TartubeChannel, "%(uploader)s - %(title)s.%(ext)s"));
        DownloadService.OrganizeOutputPath(template, AppFolder, "Some Channel", null, TartubePlaylist)
            .Should().Be(Path.Combine(TartubePlaylist, "%(uploader)s - %(title)s.%(ext)s"));
    }

    [Fact]
    public void FinalPathOption_ShouldReachYtDlpAsTemplateAndFileArguments()
    {
        var options = new OptionSet();

        DownloadService.AddFinalPathOutput(options, @"C:\Temp\with space\final.txt");

        // Two arguments for one flag: --print-to-file TEMPLATE FILE
        options.ToString().Trim().Should().Be(@"--print-to-file after_move:filepath ""C:\Temp\with space\final.txt""");
    }

    [Fact]
    public void ReadFinalPath_ShouldKeepArabicNamesIntact()
    {
        var file = Path.Combine(Path.GetTempPath(), $"mio-final-path-test-{System.Guid.NewGuid():N}.txt");
        var arabic = Path.Combine(AppFolder, "استوديو القمة Alqimmah Studio", "أعظم سيرة I بصوت： خالد الشرفي.webm");
        File.WriteAllText(file, arabic + "\n", new System.Text.UTF8Encoding(false));
        try
        {
            DownloadService.ReadFinalPath(file).Should().Be(arabic);
            File.Exists(file).Should().BeFalse("the temporary file is removed after reading");
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void ReadFinalPath_WhenYtDlpWroteNothing_ShouldReturnNull()
    {
        DownloadService.ReadFinalPath(Path.Combine(Path.GetTempPath(), "mio-final-path-missing.txt")).Should().BeNull();
    }

    [Theory]
    [InlineData(new[] { @"O:\Youtube\AntiShubohat\a.mp4", @"O:\Youtube\AntiShubohat\b.mp4", @"O:\Youtube\Other\c.mp4" }, @"O:\Youtube\AntiShubohat")]
    [InlineData(new[] { @"C:\Videos\App\AntiShubohat\new1.webm", @"C:\Videos\App\AntiShubohat\new2.webm", @"O:\Youtube\AntiShubohat\old.mp4" }, @"O:\Youtube\AntiShubohat")]
    [InlineData(new[] { @"C:\Videos\App\AntiShubohat\new1.webm" }, null)]
    [InlineData(new string[0], null)]
    public void LibraryFolderRepair_ShouldPickTheFolderHoldingMostVideosOutsideTheAppFolder(string[] paths, string? expected)
    {
        if (!System.OperatingSystem.IsWindows())
            return; // Drive-letter paths only parse as folders on Windows

        LibraryFolderRepair.PickFolder(paths, @"C:\Videos\App").Should().Be(expected);
    }
}
