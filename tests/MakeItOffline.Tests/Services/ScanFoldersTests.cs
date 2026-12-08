using System;
using System.IO;
using FluentAssertions;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Xunit;

namespace MakeItOffline.Tests.Services;

public class ScanFoldersTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", "ScanFolders");
    private static readonly string App = Path.Combine(Root, "App");

    [Fact]
    public void ForChannel_ShouldTryItsFolderTheFoldersOfItsFilesAndWhereItsNextDownloadWouldGo()
    {
        var channel = new Channel { Url = "https://www.youtube.com/@dr", Name = "Dr Talks", DownloadFolder = Path.Combine(Root, "O", "Dr Talks") };
        var oldFile = Path.Combine(Root, "Old drive", "Dr Talks", "A talk.webm");

        var folders = ScanFolders.ForChannel(channel, [oldFile, oldFile], App, Path.Combine(Root, "Library"));

        folders.Should().Equal(
            Path.Combine(Root, "O", "Dr Talks"),
            Path.Combine(Root, "Old drive", "Dr Talks"),
            Path.Combine(App, "Dr Talks"),
            Path.Combine(Root, "Library", "Dr Talks"));
    }

    [Fact]
    public void ForPlaylist_ShouldAlsoTryItsChannelsFolder()
    {
        var channel = new Channel { Url = "https://www.youtube.com/@dr", Name = "Dr Talks", DownloadFolder = Path.Combine(Root, "Dr Talks") };
        var playlist = new Playlist { Url = "https://www.youtube.com/playlist?list=x", Name = "Heart" };

        var folders = ScanFolders.ForPlaylist(playlist, channel, [], App, null);

        folders.Should().Contain(Path.Combine(Root, "Dr Talks")).And.Contain(Path.Combine(App, "Dr Talks"));
    }

    [Fact]
    public void ForAll_ShouldBeEveryOwnFolderTheAppsAndTartubes_WithoutBlanksOrRepeats()
    {
        var folders = ScanFolders.ForAll([Path.Combine(Root, "A"), null, "", Path.Combine(Root, "a") + Path.DirectorySeparatorChar], App, Path.Combine(Root, "tartube-data"));

        folders.Should().Equal(Path.Combine(Root, "A"), App, Path.Combine(Root, "tartube-data"));
    }

    [Fact]
    public void DescribeScan_ShouldSayWhatWasFoundAndWhatWasSkipped()
    {
        var result = new FileScanResult
        {
            Success = true,
            TotalVideosWithoutPaths = 261,
            MatchedVideos = 86,
            UnfinishedFilesSkipped = 30,
            ThumbnailsMatched = 2,
            MissingFolders = [Path.Combine(App, "DrOsama Younis")],
            FoldersScanned = [Root]
        };

        SubscriptionsViewModel.DescribeScan("DrOsama Younis", result).Should().Be(
            "DrOsama Younis: 86 found on disk and marked downloaded, 175 not found; 2 thumbnails added; 30 unfinished downloads skipped.");
        SubscriptionsViewModel.DescribeScan(null, result).Should().StartWith("Scan all: 86 found").And.EndWith($"Not there: {Path.Combine(App, "DrOsama Younis")}");
    }

    [Fact]
    public void DescribeScan_ShouldSayWhenNothingNeededAFileOrNoneWasFound()
    {
        SubscriptionsViewModel.DescribeScan("X", new FileScanResult { Success = true })
            .Should().Be("X: every video already has its file.");
        SubscriptionsViewModel.DescribeScan("X", new FileScanResult { Success = true, TotalVideosWithoutPaths = 175 })
            .Should().Be("X: none of the 175 videos without a file is in its folders.");
    }

    [Fact]
    public void DescribeScan_WhenNoFolderIsThere_ShouldAskAboutTheDrive()
    {
        var result = new FileScanResult { Success = false, MissingFolders = [@"O:\Backup\Youtube\X"], ErrorMessage = "Directory not found" };

        SubscriptionsViewModel.DescribeScan("X", result).Should().Contain("Is the drive connected?").And.Contain(@"O:\Backup\Youtube\X");
    }
}
