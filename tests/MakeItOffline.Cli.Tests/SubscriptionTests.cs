using FluentAssertions;

namespace MakeItOffline.Cli.Tests;

[Collection(AppCollection.Name)]
public sealed class SubscriptionTests(AppFixture app) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("clear", "textbox:Search channels and playlists...");
        await app.RunAsync("set", "Toggle List/Grid view", "off");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task SubscribeAsync(string url, string expectedName, string tab = "Channels")
    {
        await app.RunAsync("click", "+ Add");
        await app.RunAsync("type", "textbox:URL", url);
        await app.RunAsync("click", "button:Add Subscription");
        await app.RunAsync("click", $"tab:{tab}");
        await app.RunAsync("wait", $"row:{expectedName}", "--timeout", "30");
    }

    [Fact]
    public async Task AddAndUnsubscribeChannel()
    {
        await SubscribeAsync("https://www.youtube.com/@addme", "Fake addme");

        await app.RunAsync("click", "row:Fake addme >> Unsubscribe");
        await app.RunAsync("wait", "row:Fake addme", "--gone");
    }

    [Fact]
    public async Task AddDialog_ShouldCloseWithCancel()
    {
        await app.RunAsync("click", "+ Add");
        await app.RunAsync("check", "Auto-download new videos");
        await app.RunAsync("uncheck", "Auto-download new videos");
        await app.RunAsync("click", "button:Cancel");
        await app.RunAsync("wait", "button:Add Subscription", "--gone");
    }

    [Fact]
    public async Task Check_ShouldCountNewVideosOnce()
    {
        await SubscribeAsync("https://www.youtube.com/@counted", "Fake counted");

        await app.RunAsync("click", "row:Fake counted >> Check for new videos");
        await app.RunAsync("wait", "row:Fake counted", "--value", "3 videos", "--timeout", "30");
        await app.RunAsync("click", "row:Fake counted >> Check for new videos");
        await app.RunAsync("sleep", "2");

        await using var context = app.OpenDatabase();
        context.Videos.Count(v => v.Url.Contains("counted")).Should().Be(3);
    }

    [Fact]
    public async Task Details_ShouldListTheVideos()
    {
        await app.RunAsync("click", "row:Seeded channel >> View channel details");
        (await app.RunAsync("text")).Should().Contain("videos in library").And.Contain("A seeded video 2");

        await app.RunAsync("click", "button:Check for Videos");
        await app.RunAsync("click", "button:Close");
        await app.RunAsync("wait", "button:Check for Videos", "--gone");
    }

    [Fact]
    public async Task Details_ShouldLeadToTheLibrary()
    {
        await app.RunAsync("click", "row:Seeded channel >> View channel details");
        await app.RunAsync("click", "button:View in Library");
        await app.RunAsync("wait", "#VideoListBox");
        await app.RunAsync("click", "button:All Videos");
    }

    [Fact]
    public async Task AutoDownload_ShouldToggle()
    {
        await app.RunAsync("click", "row:Seeded channel >> Enable Auto-download");
        await app.RunAsync("wait", "row:Seeded channel >> Disable Auto-download");
        await app.RunAsync("click", "row:Seeded channel >> Disable Auto-download");
        await app.RunAsync("wait", "row:Seeded channel >> Enable Auto-download");
    }

    [Fact]
    public async Task Search_ShouldFilterChannels()
    {
        await app.RunAsync("type", "textbox:Search channels and playlists...", "no such channel");
        await app.RunAsync("wait", "row:Seeded channel", "--gone");
        await app.RunAsync("type", "textbox:Search channels and playlists...", "seeded");
        await app.RunAsync("wait", "row:Seeded channel");
    }

    [Fact]
    public async Task Grid_ShouldOfferTheSameActions()
    {
        await app.RunAsync("click", "Toggle List/Grid view");

        // What was searched for before does not limit what is shown
        await app.RunAsync("open", "library");
        await app.RunAsync("set", "Show", "Favorites");
        await app.RunAsync("type", "Search videos...", "nothing has this name");
        await app.RunAsync("open", "subscriptions");

        await app.RunAsync("click", "row:Seeded channel >> View videos");
        await app.RunAsync("wait", "#VideoListBox", "--value", "A seeded video 2");
        (await app.RunAsync("get", "Show")).Should().Contain("All Videos");
        (await app.RunAsync("text", "#VideoListBox")).Should().NotContain("A seeded video 01");
        await app.RunAsync("click", "button:All Videos");
    }

    [Fact]
    public async Task CheckAll_ShouldCheckEverything()
    {
        await app.RunAsync("click", "button:Check All", "--no-wait");
        await AppFixture.EventuallyAsync(
            async () => await app.RunAsync("get", "button:Check All", "enabled") == "yes", "the check is done", seconds: 60);

        await using var context = app.OpenDatabase();
        context.Channels.Single(c => c.Name == "Seeded channel").LastChecked.Should().BeAfter(DateTime.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task Playlist_ShouldRememberItsVideos()
    {
        await SubscribeAsync("https://www.youtube.com/playlist?list=mylist", "Fake mylist", "Playlists");

        await app.RunAsync("click", "row:Fake mylist >> Check for new videos");
        await app.RunAsync("wait", "row:Fake mylist", "--value", "3 videos", "--timeout", "30");
        await app.RunAsync("click", "row:Fake mylist >> Enable Auto-download");
        await app.RunAsync("wait", "row:Fake mylist >> Disable Auto-download");
        await app.RunAsync("click", "row:Fake mylist >> Disable Auto-download");

        await app.RunAsync("click", "row:Fake mylist >> View videos");
        await AppFixture.EventuallyAsync(
            async () => (await app.RowsAsync("#VideoListBox")).Length == 3, "the library shows the videos of the playlist");
        await app.RunAsync("click", "button:All Videos");

        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Playlists");
        await app.RunAsync("click", "Toggle List/Grid view");
        await app.RunAsync("wait", "row:Fake mylist >> View videos");
        await app.RunAsync("click", "row:Fake mylist >> Unsubscribe");
        await app.RunAsync("wait", "row:Fake mylist", "--gone");
    }
}
