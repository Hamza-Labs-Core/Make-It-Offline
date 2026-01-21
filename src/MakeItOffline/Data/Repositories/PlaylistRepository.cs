using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Playlist entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class PlaylistRepository : IPlaylistRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public PlaylistRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Playlist?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists
            .AsNoTracking()
            .Include(p => p.PlaylistVideos)
            .ThenInclude(pv => pv.Video)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Playlist?> GetByUrlAsync(string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Url == url);
    }

    public async Task<Playlist?> GetByPlaylistIdAsync(string playlistId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists
            .AsNoTracking()
            .Include(p => p.Channel)
            .Include(p => p.PlaylistVideos)
                .ThenInclude(pv => pv.Video)
            .FirstOrDefaultAsync(p => p.PlaylistId == playlistId);
    }

    public async Task<IEnumerable<Playlist>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Playlist>> GetSubscribedAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists
            .AsNoTracking()
            .Where(p => p.IsSubscribed)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Playlist>> GetDueForCheckAsync(int maxIntervalMinutes)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var cutoffTime = DateTime.UtcNow.AddMinutes(-maxIntervalMinutes);

        return await context.Playlists
            .AsNoTracking()
            .Where(p => p.IsSubscribed &&
                       (p.LastChecked == null || p.LastChecked < cutoffTime))
            .OrderBy(p => p.LastChecked)
            .ToListAsync();
    }

    public async Task<IEnumerable<Playlist>> GetByChannelIdAsync(int channelId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists
            .AsNoTracking()
            .Include(p => p.Channel)
            .Where(p => p.ChannelId == channelId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Playlist> AddAsync(Playlist playlist)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Playlists.Add(playlist);
        await context.SaveChangesAsync();
        return playlist;
    }

    public async Task<Playlist> UpdateAsync(Playlist playlist)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        // Check if entity is already tracked
        var existingEntry = context.ChangeTracker.Entries<Playlist>()
            .FirstOrDefault(e => e.Entity.Id == playlist.Id);

        if (existingEntry != null)
        {
            // Update tracked entity's values
            existingEntry.CurrentValues.SetValues(playlist);
        }
        else
        {
            // Attach and mark as modified
            context.Entry(playlist).State = EntityState.Modified;
        }

        await context.SaveChangesAsync();
        return playlist;
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var playlist = await context.Playlists.FindAsync(id);
        if (playlist != null)
        {
            context.Playlists.Remove(playlist);
            await context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists.AnyAsync(p => p.Url == url);
    }

    public async Task<int> GetTotalCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists.CountAsync();
    }

    public async Task<int> GetSubscribedCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Playlists.CountAsync(p => p.IsSubscribed);
    }
}
