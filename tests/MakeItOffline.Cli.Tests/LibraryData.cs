using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Tags, collections and library folders that tests put straight into the test database, and take out again.
/// </summary>
internal static class LibraryData
{
    /// <summary>Makes tags named "prefix 01", "prefix 02", ... that no video has.</summary>
    public static async Task SeedTagsAsync(this AppFixture app, string prefix, int count)
    {
        await using var context = app.OpenDatabase();
        for (var i = 1; i <= count; i++)
        {
            context.Tags.Add(new Tag { Name = $"{prefix} {i:00}", Color = "#94A3B8", CreatedAt = DateTime.UtcNow });
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Tags the videos with these titles, making the tag when it does not exist.</summary>
    public static async Task TagVideosAsync(this AppFixture app, string tagName, params string[] titles)
    {
        await using var context = app.OpenDatabase();
        var tag = await context.Tags.FirstOrDefaultAsync(t => t.Name == tagName)
                  ?? context.Tags.Add(new Tag { Name = tagName, Color = "#3B82F6", CreatedAt = DateTime.UtcNow }).Entity;
        foreach (var video in await context.Videos.Include(v => v.Tags).Where(v => titles.Contains(v.Title)).ToListAsync())
        {
            if (video.Tags.All(t => t.Name != tagName))
                video.Tags.Add(tag);
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Removes every tag; the videos stay.</summary>
    public static async Task ForgetTagsAsync(this AppFixture app)
    {
        await using var context = app.OpenDatabase();
        context.Tags.RemoveRange(await context.Tags.Include(t => t.Videos).ToListAsync());
        await context.SaveChangesAsync();
    }

    /// <summary>Removes every collection; the videos stay.</summary>
    public static async Task ForgetCollectionsAsync(this AppFixture app)
    {
        await using var context = app.OpenDatabase();
        context.Collections.RemoveRange(await context.Collections.Include(c => c.Videos).ToListAsync());
        await context.SaveChangesAsync();
    }

    /// <summary>Deletes library folders by name, leaving their videos, channels and playlists in none.</summary>
    public static async Task ForgetLibraryFoldersAsync(this AppFixture app, params string[] names)
    {
        await using var context = app.OpenDatabase();
        var ids = await context.Folders.Where(f => names.Contains(f.Name)).Select(f => f.Id).ToListAsync();
        await context.Videos.Where(v => v.FolderId != null && ids.Contains(v.FolderId.Value)).ExecuteUpdateAsync(s => s.SetProperty(v => v.FolderId, (int?)null));
        await context.Channels.Where(c => c.LibraryFolderId != null && ids.Contains(c.LibraryFolderId.Value)).ExecuteUpdateAsync(s => s.SetProperty(c => c.LibraryFolderId, (int?)null));
        await context.Playlists.Where(p => p.LibraryFolderId != null && ids.Contains(p.LibraryFolderId.Value)).ExecuteUpdateAsync(s => s.SetProperty(p => p.LibraryFolderId, (int?)null));
        await context.Folders.Where(f => f.ParentFolderId != null && ids.Contains(f.ParentFolderId.Value)).ExecuteUpdateAsync(s => s.SetProperty(f => f.ParentFolderId, (int?)null));
        await context.Folders.Where(f => ids.Contains(f.Id)).ExecuteDeleteAsync();
    }
}
