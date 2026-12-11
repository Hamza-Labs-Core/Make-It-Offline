using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Putting a channel in a library folder from Subscriptions. Its download folder and Open folder stay the same.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class SubscriptionLibraryFolderTests(AppFixture app) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await app.RunAsync("home");
        await app.DismissNoticesAsync();
        await app.RunAsync("open", "subscriptions");
        await app.RunAsync("click", "tab:Channels");
        await app.RunAsync("clear", "textbox:Search channels and playlists...");
        await app.RunAsync("set", "Toggle List/Grid view", "off");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<string?> DownloadFolderOfSeededChannelAsync()
    {
        await using var context = app.OpenDatabase();
        return (await context.Channels.AsNoTracking().SingleAsync(c => c.Name == "Seeded channel")).DownloadFolder;
    }

    [Fact]
    public async Task ChannelMenu_ShouldAddToLibraryFolder()
    {
        var downloadFolderBefore = await DownloadFolderOfSeededChannelAsync();
        try
        {
            await app.RunAsync("menu", "row:Seeded channel >> More actions for Seeded channel", "Library folder…");
            (await app.RunAsync("text", "#SourceFolderPicker")).Should().Contain("files on disk are not moved");
            (await app.RunAsync("get", "#SourceFolderPicker >> button:Take out of library folder", "enabled")).Should().Be("no");
            await app.RunAsync("type", "New library folder name", "Subscribed music");
            await app.RunAsync("click", "#SourceFolderPicker >> button:Make folder");
            await app.RunAsync("click", "#SourceFolderPicker >> button:Put in folder");
            // The status line says so for a few seconds only, so wait for what was saved
            await AppFixture.EventuallyAsync(
                async () =>
                {
                    await using var context = app.OpenDatabase();
                    return (await context.Channels.AsNoTracking().SingleAsync(c => c.Name == "Seeded channel")).LibraryFolderId != null;
                },
                "the channel is in the new folder",
                explain: async () => app.ReadLog("ibrary folder"));

            await using (var context = app.OpenDatabase())
            {
                var channel = await context.Channels.AsNoTracking().SingleAsync(c => c.Name == "Seeded channel");
                var folder = await context.Folders.AsNoTracking().SingleAsync(f => f.Name == "Subscribed music");
                channel.LibraryFolderId.Should().Be(folder.Id);
                channel.DownloadFolder.Should().Be(downloadFolderBefore, "library folders never change where files go");
            }

            // The Library's tree shows the channel inside the folder
            await app.RunAsync("open", "library");
            await app.RunAsync("vm", "set", "Library.IsLibraryFoldersSectionOpen", "true");
            await app.RunAsync("vm", "run", "FolderTree.ExpandAll");
            await app.RunAsync("wait", "treeitem:Seeded channel");
            await app.RunAsync("vm", "set", "Library.IsOrganizerOpen", "false");

            await app.RunAsync("open", "subscriptions");
            await app.RunAsync("click", "tab:Channels");
            await app.RunAsync("menu", "row:Seeded channel >> More actions for Seeded channel", "Library folder…");
            await app.RunAsync("click", "#SourceFolderPicker >> button:Take out of library folder");
            await AppFixture.EventuallyAsync(
                async () =>
                {
                    await using var context = app.OpenDatabase();
                    return (await context.Channels.AsNoTracking().SingleAsync(c => c.Name == "Seeded channel")).LibraryFolderId == null;
                },
                "the channel left the folder");

            // Open folder still works as before
            await app.RunAsync("menu", "row:Seeded channel >> More actions for Seeded channel", "Open folder");
        }
        finally
        {
            await app.ForgetLibraryFoldersAsync("Subscribed music");
            await app.RunAsync("vm", "run", "FolderTree.LoadFolders");
        }
    }
}
