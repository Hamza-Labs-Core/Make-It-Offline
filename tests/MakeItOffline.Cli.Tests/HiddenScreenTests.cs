using FluentAssertions;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Features that exist, but that no button of the application leads to.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class HiddenScreenTests(AppFixture app)
{
    private async Task OpenAsync(string screen)
    {
        await app.RunAsync("home");
        await app.RunAsync("open", screen);
    }

    private async Task CloseAsync() => await app.RunAsync("close");

    /// <summary>
    /// The screen suggests titles and collects filters, but does not show results yet.
    /// </summary>
    [Fact]
    public async Task Search_ShouldSuggestFilterSaveAndReset()
    {
        await OpenAsync("search");
        await app.RunAsync("type", "textbox:Search videos...", "A seeded video 03");
        await AppFixture.EventuallyAsync(async () => (await app.RunAsync("text")).Contains("A seeded video 03"), "it is suggested");

        await app.RunAsync("click", "button:Filters");
        await app.RunAsync("type", "textbox:Uploader", "Even uploader");
        await app.RunAsync("set", "number:Duration (minutes)", "2");
        await app.RunAsync("set", "Downloaded After", "2026-01-31");
        await app.RunAsync("click", "button:Apply Filters");
        (await app.RunAsync("vm", "get", "Search.SearchResultsText")).Should().Contain("3 active filters");

        await app.RunAsync("vm", "run", "Search.SaveSearch", "My search");
        await app.RunAsync("wait", "button:Load");
        await app.RunAsync("click", "button:Load");
        await app.RunAsync("click", "button:Toggle Favorite");
        await app.RunAsync("click", "button:Delete");
        await app.RunAsync("wait", "button:Load", "--gone");
        await app.RunAsync("click", "button:Reset Filters");
        await app.RunAsync("click", "Search syntax help");
        await CloseAsync();
    }

    [Fact]
    public async Task Folders_ShouldBeCreatedFoundAndDeleted()
    {
        await OpenAsync("folders");
        await app.RunAsync("click", "button:New");
        await app.RunAsync("wait", "treeitem:New Folder");
        await app.RunAsync("click", "button:Collapse All");
        (await app.RunAsync("menu", "treeitem:New Folder")).Should().Contain("Delete");
        await app.RunAsync("menu", "treeitem:New Folder", "New Subfolder");
        await AppFixture.EventuallyAsync(
            () =>
            {
                using var context = app.OpenDatabase();
                return Task.FromResult(context.Folders.Any(f => f.ParentFolderId != null));
            },
            "the folder has a subfolder");

        // The subfolder is kept, and moves up
        await app.RunAsync("menu", "treeitem:New Folder[1]", "Delete");
        await AppFixture.EventuallyAsync(
            () =>
            {
                using var context = app.OpenDatabase();
                return Task.FromResult(context.Folders.Count() == 1 && context.Folders.All(f => f.ParentFolderId == null));
            },
            "only the subfolder is left");
        await app.RunAsync("menu", "treeitem:New Folder", "Delete");
        await AppFixture.EventuallyAsync(
            () =>
            {
                using var context = app.OpenDatabase();
                return Task.FromResult(!context.Folders.Any());
            },
            "the folder is gone");
        await CloseAsync();
    }

    [Fact]
    public async Task Tags_ShouldBeCreatedAndRemoved()
    {
        await OpenAsync("tags");
        await app.RunAsync("type", "textbox:Add tag...", "lecture");
        await app.RunAsync("press", "Enter", "textbox:Add tag...");
        await app.RunAsync("wait", "Remove tag");
        await app.RunAsync("click", "Remove tag");
        await app.RunAsync("wait", "Remove tag", "--gone");
        await CloseAsync();

        await using var context = app.OpenDatabase();
        context.Tags.Should().ContainSingle(t => t.Name == "lecture");
    }

    [Fact]
    public async Task Bandwidth_ShouldBeSaved()
    {
        await OpenAsync("bandwidth-settings");
        await app.RunAsync("check", "Enable bandwidth limiting for downloads");
        await app.RunAsync("click", "button:5 MB/s");
        await app.RunAsync("check", "Apply bandwidth limit only during specific hours");
        await app.RunAsync("set", "Start time", "22:00");
        await app.RunAsync("set", "End time", "06:00");
        await app.RunAsync("click", "button:Save");
        await AppFixture.EventuallyAsync(() => Task.FromResult(app.ReadSettings().Bandwidth.LimitKbps == 5120), "it is saved");
        app.ReadSettings().Bandwidth.ScheduleEnabled.Should().BeTrue();

        await app.RunAsync("click", "button:Reset to Defaults");
        await app.RunAsync("click", "button:Save");
        await CloseAsync();
    }

    [Fact]
    public async Task Subtitles_ShouldBeSaved()
    {
        await OpenAsync("subtitle-settings");
        await app.RunAsync("check", "Automatically download subtitles for all videos");
        await app.RunAsync("set", "combobox:Subtitle format", "VTT (WebVTT)");
        var languages = (await app.RunAsync("options", "combobox:Preferred Languages")).Split('\n');
        languages.Should().NotBeEmpty();
        await app.RunAsync("set", "combobox:Preferred Languages", languages[^1].Trim());
        await app.RunAsync("click", "button:Add");
        await app.RunAsync("click", "button:Save");
        await AppFixture.EventuallyAsync(() => Task.FromResult(app.ReadSettings().Subtitle.Format.ToString() == "VTT"), "it is saved");

        await app.RunAsync("click", "button:Reset to Defaults");
        await app.RunAsync("click", "button:Save");
        await CloseAsync();
    }

    [Fact]
    public async Task Translation_ShouldNeedAnAccount()
    {
        await OpenAsync("translation-settings");
        (await app.RunAsync("get", "button:Test Connection", "enabled")).Should().Be("no");
        await app.RunAsync("type", "textbox:API Key", "secret");
        (await app.RunAsync("get", "textbox:API Key")).Should().Be("******", "a hidden password must stay hidden");
        await app.RunAsync("click", "button:Show");
        await app.RunAsync("click", "button:Hide");
        await app.RunAsync("set", "Batch size", "20");
        await app.RunAsync("click", "button:Reset to Defaults");
        await CloseAsync();
    }

    [Fact]
    public async Task Updates_ShouldBeChecked()
    {
        await OpenAsync("update-settings");
        await app.RunAsync("uncheck", "Check for yt-dlp updates on startup");
        await app.RunAsync("click", "button:Save Preferences");
        await AppFixture.EventuallyAsync(() => Task.FromResult(!app.ReadSettings().Update.CheckForUpdatesOnStartup), "it is saved");
        await CloseAsync();
    }

    [Fact]
    public async Task Player_ShouldChangeSpeedAndVolume()
    {
        await OpenAsync("player");
        await app.RunAsync("click", "button:1.5x");
        (await app.RunAsync("vm", "get", "VideoPlayer.PlaybackSpeed")).Should().Be("1.5");
        await app.RunAsync("set", "slider:Volume", "0.25");
        (await app.RunAsync("get", "slider:Volume")).Should().Be("0.25");
        await app.RunAsync("click", "Mute (M)");
        // The progress bar is reachable by name; clicking it seeks (handled pointer events are listened to)
        await app.RunAsync("get", "slider:Playback position");
        await CloseAsync();
    }

    [Fact]
    public async Task SettingsWindow_ShouldSave()
    {
        await OpenAsync("settings-window");
        await app.RunAsync("set", "Delay between downloads (ms)", "200");
        await app.RunAsync("click", "button:Save Changes");
        await AppFixture.EventuallyAsync(() => Task.FromResult(app.ReadSettings().DelayBetweenDownloadsMs == 200), "it is saved");
        await CloseAsync();
    }

    [Fact]
    public async Task Schedule_ShouldBeAddedSwitchedAndDeleted()
    {
        await app.RunAsync("vm", "run", "ScheduledDownload.ShowAddDialog");
        await app.RunAsync("vm", "set", "ScheduledDownload.NewScheduleName", "Nightly");
        await app.RunAsync("vm", "set", "ScheduledDownload.NewScheduleUrl", "https://www.youtube.com/watch?v=schedule001");
        await app.RunAsync("vm", "set", "ScheduledDownload.NewScheduleType", "Daily");
        await app.RunAsync("vm", "set", "ScheduledDownload.NewScheduleNextRunTime", "2030-01-01");
        await app.RunAsync("vm", "run", "ScheduledDownload.AddSchedule");
        (await app.RunAsync("vm", "get", "ScheduledDownload.Schedules")).Should().Contain("Nightly");

        await app.RunAsync("vm", "run", "ScheduledDownload.ToggleSchedule", "Nightly");
        await app.RunAsync("vm", "run", "ScheduledDownload.DeleteSchedule", "Nightly");
        (await app.RunAsync("vm", "get", "ScheduledDownload.Schedules")).Should().Be("(empty)");
        (await app.FailAsync("vm", "set", "ScheduledDownload.NewScheduleType", "Sometimes")).Should().Contain("Daily");
    }
}
