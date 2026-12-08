using FluentAssertions;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Importing YouTube subscriptions from Google Takeout's subscriptions.csv: the preview, merging into channels
/// already in the library, and checking the new ones.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class SubscriptionImportTests(AppFixture app) : IAsyncLifetime
{
    private const string ExistingId = "UCimportexisting00000001";
    private const string NewId = "UCimportnewcomer00000002";

    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("clear", "textbox:Search channels and playlists...");
        await app.RunAsync("set", "Toggle List/Grid view", "off");
    }

    public async Task DisposeAsync()
    {
        await app.ForgetChannelsAtAsync(ExistingId);
        await app.ForgetChannelsAtAsync(NewId);
    }

    [Fact]
    public async Task TakeoutFile_ShouldPreviewThenAddTheNewChannelAndMergeTheKnownOne()
    {
        await using (var context = app.OpenDatabase())
        {
            context.Channels.Add(new Channel
            {
                Url = "https://www.youtube.com/@importexisting",
                Name = "Import existing",
                ChannelId = ExistingId,
                IsSubscribed = true,
                LastChecked = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        await app.RunAsync("vm", "run", "Subscriptions.Refresh");
        var file = await Workflows.WriteTakeoutCsvAsync(app, "import", ("Its Takeout name", ExistingId), ("Imported newcomer", NewId));

        await app.RunAsync("click", "button:Import…");
        await app.RunAsync("pick", file);
        await app.RunAsync("click", "button:Choose file…");
        await app.RunAsync("wait", "text:Will merge into Import existing", "--timeout", "30");
        var preview = await app.RunAsync("text");
        preview.Should().Contain("Imported newcomer").And.Contain("Not readable (line 4)").And.Contain("2 of 2 selected");

        await app.RunAsync("check", "Check imported channels now");
        await app.RunAsync("click", "button:Import");
        await app.RunAsync("wait", "text:1 added, 1 merged into existing channels", "--timeout", "30");
        await app.RunAsync("click", "button:Close");

        await using (var context = app.OpenDatabase())
        {
            (await context.Channels.CountAsync(c => c.ChannelId == ExistingId)).Should().Be(1, "the known channel is not added twice");
            (await context.Channels.SingleAsync(c => c.ChannelId == ExistingId)).ExtraUrls
                .Should().Be($"https://www.youtube.com/channel/{ExistingId}");
            var added = await context.Channels.SingleAsync(c => c.ChannelId == NewId);
            added.Url.Should().Be($"https://www.youtube.com/channel/{NewId}");
            added.IsSubscribed.Should().BeTrue();
        }

        // The import is an operation in the Queue, and so is the check of the new channel (only that one)
        await app.RunAsync("open", "queue");
        await app.RunAsync("click", "tab:Operations");
        await AppFixture.EventuallyAsync(async () =>
        {
            var operations = await app.RunAsync("text");
            return operations.Contains("Import 2 subscription(s) from import-subscriptions.csv")
                   && (operations.Contains("Check Imported newcomer") || operations.Contains($"Check Fake {NewId}"));
        }, "the import and the check of the new channel are listed", seconds: 60);
        (await app.RunAsync("text")).Should().NotContain("Check Import existing");

        // Its details arrive, and its folder can be opened before its first download, like one added with + Add
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("wait", $"row:Fake {NewId}", "--timeout", "30");
        await app.RunAsync("menu", $"row:Fake {NewId} >> More actions for Fake {NewId}", "Open folder");
        (await app.RunAsync("opened")).Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task UntickedRows_ShouldNotBeImported()
    {
        var file = await Workflows.WriteTakeoutCsvAsync(app, "untick", ("Imported newcomer", NewId));

        await app.RunAsync("click", "button:Import…");
        await app.RunAsync("pick", file);
        await app.RunAsync("click", "button:Choose file…");
        await app.RunAsync("wait", "button:Select none", "--timeout", "30");
        await app.RunAsync("uncheck", "Import Imported newcomer");
        (await app.RunAsync("get", "button:Import", "enabled")).Should().Be("no");
        await app.RunAsync("click", "button:Select all");
        await app.RunAsync("click", "button:Select none");
        await app.RunAsync("click", "button:Close");
        await app.RunAsync("wait", "button:Choose file…", "--gone");

        await using var context = app.OpenDatabase();
        (await context.Channels.CountAsync(c => c.ChannelId == NewId)).Should().Be(0);
    }
}
