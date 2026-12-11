using FluentAssertions;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Every screen can be opened, read, pictured and left by commands.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class ScreenTests(AppFixture app)
{
    private static readonly string[] Dialogs = ["add-download", "add-url", "add-urls", "add-subscription", "settings"];
    private static readonly string[] Pages = ["library", "queue", "subscriptions"];

    [Fact]
    public async Task EveryScreen_ShouldOpenAndOnlyHaveControlsWithAName()
    {
        await app.RunAsync("home");
        var screens = (await app.RunAsync("screens")).Split('\n').Select(l => l.Split(' ')[0].Trim()).ToList();
        // 17 since v0.3.19: the bandwidth, clipboard, update and subtitle panels became Settings pages
        screens.Should().HaveCountGreaterThan(16);

        foreach (var screen in screens)
        {
            (await app.RunAsync("open", screen)).Should().Be($"Opened {screen}");
            (await app.RunAsync("text")).Should().NotBeEmpty($"{screen} must show something");

            var controls = (await app.RunAsync("tree")).Split('\n').Skip(1).Where(l => !l.TrimStart().StartsWith('(')).ToList();
            controls.Should().NotBeEmpty($"{screen} must offer something");
            controls.Where(c => !c.Contains('"')).Should().BeEmpty($"every control of {screen} needs a name");

            var picture = Path.Combine(app.Root, $"{screen}.png");
            await app.RunAsync("screenshot", picture);
            new FileInfo(picture).Length.Should().BeGreaterThan(1000, $"{screen} must not be blank");

            await LeaveAsync(screen);
        }
    }

    private async Task LeaveAsync(string screen)
    {
        if (screen is "settings" or "repair-split")
        {
            await app.RunAsync("click", "button:Close");
        }
        else if (screen == "notification")
        {
            await app.RunAsync("click", "button:Dismiss");
        }
        else if (screen == "job")
        {
            await app.RunAsync("vm", "run", "StatusBar.CancelAll");
        }
        else if (Dialogs.Contains(screen))
        {
            await app.RunAsync("click", "button:Cancel");
        }
        else if (!Pages.Contains(screen))
        {
            (await app.RunAsync("close")).Should().StartWith("Closed");
        }
    }
}
