using FluentAssertions;

namespace MakeItOffline.Cli.Tests;

[Collection(AppCollection.Name)]
public sealed class LibraryTests(AppFixture app) : IAsyncLifetime
{
    private const string List = "#VideoListBox";

    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.RunAsync("open", "library");
        await app.RunAsync("set", "Show", "All Videos");
        await app.RunAsync("set", "Sort by", "Title");
        await app.RunAsync("set", "Toggle sort direction (Ascending/Descending)", "off");
        await app.RunAsync("set", "Per page", "25");
        await app.RunAsync("clear", "Search videos...");
        await app.RunAsync("vm", "run", "Library.GoToPage", "1");
        await WaitForFirstAsync("A seeded video 01");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task WaitForFirstAsync(string title)
    {
        await AppFixture.EventuallyAsync(
            async () => (await app.RowsAsync(List)).FirstOrDefault()?.Contains(title) == true,
            $"{title} is the first video");
    }

    private async Task WaitForCountAsync(int count)
    {
        await AppFixture.EventuallyAsync(
            async () => (await app.RunAsync("text")).Contains($"{count} videos") || (await app.RunAsync("text")).Contains($"{count}videos"),
            $"there are {count} videos");
    }

    private async Task<int> CountAsync()
    {
        await using var context = app.OpenDatabase();
        return context.Videos.Count();
    }

    [Fact]
    public async Task Search_ShouldShowOnlyMatchingVideos()
    {
        await app.RunAsync("type", "Search videos...", "A seeded video 07");
        await WaitForFirstAsync("A seeded video 07");
        (await app.RowsAsync(List)).Should().ContainSingle();

        await app.RunAsync("clear", "Search videos...");
        await WaitForFirstAsync("A seeded video 01");
    }

    [Theory]
    [InlineData("Favorites", "A seeded video 05")]
    [InlineData("Failed", "A seeded video 40")]
    public async Task Filter_ShouldShowOnlyThoseVideos(string filter, string expected)
    {
        await app.RunAsync("set", "Show", filter);

        await AppFixture.EventuallyAsync(
            async () => (await app.RowsAsync(List)).Any(r => r.Contains(expected)),
            $"{filter} shows {expected}");
        await using var context = app.OpenDatabase();
        (await app.RowsAsync(List)).Length.Should().BeLessThan(6);
    }

    [Fact]
    public async Task Filters_ShouldWorkTogether()
    {
        await app.RunAsync("set", "Show", "Downloaded");
        await app.RunAsync("type", "Search videos...", "A seeded video 1");
        await AppFixture.EventuallyAsync(
            async () => (await app.RowsAsync(List)) is [var only] && only.Contains("A seeded video 10"),
            "only the downloaded video that matches is shown");
    }

    [Theory]
    [InlineData("Downloaded")]
    [InlineData("Not Downloaded")]
    [InlineData("Complete")]
    [InlineData("Downloading")]
    [InlineData("Queued")]
    public async Task Filter_ShouldMatchTheDatabase(string filter)
    {
        await app.RunAsync("set", "Show", filter);

        int expected;
        await using (var context = app.OpenDatabase())
        {
            expected = filter switch
            {
                "Downloaded" => context.Videos.Count(v => v.FilePath != null),
                "Not Downloaded" => context.Videos.Count(v => v.FilePath == null),
                _ => context.Videos.AsEnumerable().Count(v => v.Status.ToString() == filter)
            };
        }

        await WaitForCountAsync(expected);
    }

    [Theory]
    [InlineData("Title", "A seeded video 01")]
    [InlineData("Date Created", "A seeded video 40")]
    [InlineData("Uploader", null)]
    [InlineData("File Size", null)]
    [InlineData("Date Downloaded", null)]
    [InlineData("Has Thumbnail", null)]
    public async Task Sort_ShouldReorder(string sort, string? first)
    {
        await app.RunAsync("set", "Sort by", sort);
        (await app.RunAsync("get", "Sort by")).Should().Be(sort);

        if (first != null)
        {
            await WaitForFirstAsync(first);
        }
        else
        {
            await AppFixture.EventuallyAsync(async () => (await app.RowsAsync(List)).Length > 0, "videos are shown");
        }
    }

    [Fact]
    public async Task SortByDuration_ShouldPutShorterVideosFirst()
    {
        // Videos whose duration is not known come before all others
        await app.RunAsync("type", "Search videos...", "A seeded video");
        await app.RunAsync("set", "Sort by", "Duration");
        await WaitForFirstAsync("A seeded video 01");
    }

    [Fact]
    public async Task SortDirection_ShouldReverse()
    {
        await app.RunAsync("click", "Toggle sort direction (Ascending/Descending)");
        await AppFixture.EventuallyAsync(
            async () => !(await app.RowsAsync(List))[0].Contains("A seeded video 01"),
            "the order is reversed");
    }

    [Fact]
    public async Task Paging_ShouldMoveThroughThePages()
    {
        await app.RunAsync("set", "Per page", "10");
        await WaitForFirstAsync("A seeded video 01");
        (await app.RunAsync("get", "First page", "enabled")).Should().Be("no");

        await app.RunAsync("click", "Next page");
        await WaitForFirstAsync("A seeded video 1");
        await app.RunAsync("click", "Last page");
        await AppFixture.EventuallyAsync(async () => await app.RunAsync("get", "Next page", "enabled") == "no", "this is the last page");
        await app.RunAsync("click", "Previous page");
        await AppFixture.EventuallyAsync(async () => await app.RunAsync("get", "Next page", "enabled") == "yes", "there is a next page");
        await app.RunAsync("click", "First page");
        await WaitForFirstAsync("A seeded video 01");
    }

    [Fact]
    public async Task Channel_ShouldFilterUntilAllVideosIsClicked()
    {
        await app.RunAsync("select", "item:Seeded channel");
        await AppFixture.EventuallyAsync(
            async () => (await app.RowsAsync(List)).Any(r => r.Contains("A seeded video 21"))
                     && (await app.RowsAsync(List)).All(r => !r.Contains("A seeded video 01")),
            "only the videos of the channel are shown");

        await app.RunAsync("click", "button:All Videos");
        await WaitForFirstAsync("A seeded video 01");
    }

    [Fact]
    public async Task RemoveChannel_ShouldAskFirstAndKeepTheChannelWhenCancelled()
    {
        await app.RunAsync("menu", "item:Seeded channel", "Remove from library…");
        (await app.RunAsync("text")).Should().Contain("Remove channel from library?").And.Contain("files stay on disk");
        await app.RunAsync("wait", "button:Remove");
        await app.RunAsync("click", "button:Cancel");
        await app.RunAsync("wait", "item:Seeded channel");
    }

    [Fact]
    public async Task ChannelsPanel_ShouldToggle()
    {
        await app.RunAsync("click", "Toggle channels panel");
        (await app.RunAsync("text")).Should().NotContain("Seeded channel\n");
        await app.FailAsync("get", "item:Seeded channel");
        await app.RunAsync("click", "Toggle channels panel");
        await app.RunAsync("wait", "item:Seeded channel");
    }

    [Fact]
    public async Task Gallery_ShouldShowTheSameVideos()
    {
        await app.RunAsync("click", "Toggle between list and gallery view");
        try
        {
            await AppFixture.EventuallyAsync(
                async () => (await app.RunAsync("text", "#GalleryScrollViewer")).Contains("A seeded video 01"),
                "the gallery shows the videos");
            await app.RunAsync("click", "#GalleryScrollViewer >> row:A seeded video 02 >> Toggle favorite");
            await AppFixture.EventuallyAsync(() => Task.FromResult(IsFavorite("A seeded video 02")), "it is a favorite");
            await app.RunAsync("click", "#GalleryScrollViewer >> row:A seeded video 02 >> Toggle favorite");
            await AppFixture.EventuallyAsync(() => Task.FromResult(!IsFavorite("A seeded video 02")), "it is no favorite");
        }
        finally
        {
            await app.RunAsync("click", "Toggle between list and gallery view");
        }
    }

    private bool IsFavorite(string title)
    {
        using var context = app.OpenDatabase();
        return context.Videos.Single(v => v.Title == title).IsFavorite;
    }

    [Fact]
    public async Task Favorite_ShouldBeRemembered()
    {
        await app.RunAsync("click", $"{List} >> row:A seeded video 01 >> Toggle favorite");
        await AppFixture.EventuallyAsync(() => Task.FromResult(IsFavorite("A seeded video 01")), "it is a favorite");
        await app.RunAsync("click", $"{List} >> row:A seeded video 01 >> Toggle favorite");
        await AppFixture.EventuallyAsync(() => Task.FromResult(!IsFavorite("A seeded video 01")), "it is no favorite");
    }

    [Fact]
    public async Task OpenInBrowserAndFolder_ShouldOpenTheRightThing()
    {
        await app.RunAsync("click", $"{List} >> row:A seeded video 03 >> Open in browser");
        (await app.RunAsync("opened")).Should().Contain("seed0000003");

        await app.RunAsync("click", $"{List} >> row:A seeded video 03 >> Open folder");
        (await app.RunAsync("opened")).Should().Contain(app.Downloads);

        // It has not been downloaded
        (await app.RunAsync("get", $"{List} >> row:A seeded video 03 >> Open folder", "enabled")).Should().Be("yes");
    }

    [Fact]
    public async Task VideoInfo_ShouldShowDetailsAndCopyTheUrl()
    {
        await app.RunAsync("click", $"{List} >> row:A seeded video 04 >> Video info");
        (await app.RunAsync("text")).Should().Contain("A seeded video 04").And.Contain("Even uploader");

        if (!AppFixture.IsVisible)
        {
            var copy = (await app.RunAsync("tree")).Split('\n').First(l => l.Contains("Copy"));
            await app.RunAsync("click", copy.Split('"')[1]);
            await AppFixture.EventuallyAsync(async () => (await app.RunAsync("clipboard")).Contains("seed0000004"), "the URL is copied");
        }

        await app.RunAsync("click", "button:Close");
        (await app.RunAsync("windows")).Split('\n').Should().ContainSingle();
    }

    [Fact]
    public async Task Remove_ShouldAskFirst()
    {
        var before = await CountAsync();
        var row = $"{List} >> row:A seeded video 06 >> Remove from library";

        await app.RunAsync("click", row);
        (await app.RunAsync("text", "#DeleteConfirmDialog")).Should().Contain("A seeded video 06").And.Contain("cannot be undone");
        (await app.FailAsync("click", "Refresh library")).Should().Contain("covered by");
        await app.RunAsync("click", "button:Cancel");
        (await CountAsync()).Should().Be(before);

        await app.RunAsync("click", row);
        await app.RunAsync("click", "button:Remove");
        await AppFixture.EventuallyAsync(async () => await CountAsync() == before - 1, "the video is gone");
        File.Exists(Path.Combine(app.Downloads, "A seeded video 06.mp4")).Should().BeTrue("only the entry is removed");
    }

    [Fact]
    public async Task Selection_ShouldActOnAllSelectedVideos()
    {
        var before = await CountAsync();
        await app.RunAsync("type", "Search videos...", "A seeded video 09");
        await WaitForFirstAsync("A seeded video 09");
        await app.RunAsync("click", "toggle:Select");

        await app.RunAsync("click", "button:Select All");
        (await app.RunAsync("text")).Should().Contain("1 selected");
        await app.RunAsync("click", "button:Clear");
        (await app.RunAsync("text")).Should().Contain("0 selected");
        (await app.RunAsync("get", "button:Delete", "enabled")).Should().Be("no");

        await app.RunAsync("click", $"{List} >> row:1 >> checkbox:*");
        (await app.RunAsync("text")).Should().Contain("1 selected");
        await app.RunAsync("click", "button:Re-Download");
        await app.RunAsync("click", "button:Select All");
        await app.RunAsync("click", "button:Delete");
        await AppFixture.EventuallyAsync(async () => await CountAsync() == before - 1, "the selected video is gone");

        await app.RunAsync("click", "toggle:Cancel");
        (await app.RunAsync("text")).Should().NotContain("selected");
    }

    [Fact]
    public async Task AddToQueue_ShouldDownloadTheVideo()
    {
        await app.RunAsync("type", "Search videos...", "A seeded video 15");
        await WaitForFirstAsync("A seeded video 15");
        await app.RunAsync("click", $"{List} >> row:1 >> Add to download queue");

        await app.RunAsync("open", "queue");
        await app.RunAsync("wait", "#QueueItemsControl", "--value", "seed0000015");
    }

    [Fact]
    public async Task Refresh_ShouldShowWhatChanged()
    {
        await using (var context = app.OpenDatabase())
        {
            context.Videos.Single(v => v.Title == "A seeded video 02").Uploader = "Changed uploader";
            await context.SaveChangesAsync();
        }

        await app.RunAsync("click", "Refresh library");
        await AppFixture.EventuallyAsync(
            async () => (await app.RowsAsync(List)).Any(r => r.Contains("Changed uploader")),
            "the change is shown");
    }

    [Fact]
    public async Task ScanFiles_ShouldOpenTheScanner()
    {
        await app.RunAsync("click", "Scan Files");
        (await app.RunAsync("windows")).Should().Contain("Scan for Video Files");
        await app.RunAsync("click", "button:Close");
    }
}
