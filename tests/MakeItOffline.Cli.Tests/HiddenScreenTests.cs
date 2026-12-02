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
}
