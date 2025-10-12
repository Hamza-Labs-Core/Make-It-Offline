using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Playlist entity operations
/// </summary>
public class PlaylistRepository : IPlaylistRepository
{
    private readonly MakeItOfflineDbContext _context;

    public PlaylistRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<Playlist?> GetByIdAsync(int id)
    {
        return await _context.Playlists
            .Include(p => p.PlaylistVideos)
            .ThenInclude(pv => pv.Video)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Playlist?> GetByUrlAsync(string url)
    {
        return await _context.Playlists
            .FirstOrDefaultAsync(p => p.Url == url);
    }

    public async Task<Playlist?> GetByPlaylistIdAsync(string playlistId)
    {
        return await _context.Playlists
            .Include(p => p.Channel)
            .Include(p => p.PlaylistVideos)
                .ThenInclude(pv => pv.Video)
            .FirstOrDefaultAsync(p => p.PlaylistId == playlistId);
    }

    public async Task<IEnumerable<Playlist>> GetAllAsync()
    {
        return await _context.Playlists
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Playlist>> GetSubscribedAsync()
    {
        return await _context.Playlists
            .Where(p => p.IsSubscribed)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Playlist>> GetDueForCheckAsync(int maxIntervalMinutes)
    {
        var cutoffTime = DateTime.UtcNow.AddMinutes(-maxIntervalMinutes);

        return await _context.Playlists
            .Where(p => p.IsSubscribed &&
                       (p.LastChecked == null || p.LastChecked < cutoffTime))
            .OrderBy(p => p.LastChecked)
            .ToListAsync();
    }

    public async Task<IEnumerable<Playlist>> GetByChannelIdAsync(int channelId)
    {
        return await _context.Playlists
            .Include(p => p.Channel)
            .Where(p => p.ChannelId == channelId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Playlist> AddAsync(Playlist playlist)
    {
        _context.Playlists.Add(playlist);
        await _context.SaveChangesAsync();
        return playlist;
    }

    public async Task<Playlist> UpdateAsync(Playlist playlist)
    {
        _context.Playlists.Update(playlist);
        await _context.SaveChangesAsync();
        return playlist;
    }

    public async Task DeleteAsync(int id)
    {
        var playlist = await _context.Playlists.FindAsync(id);
        if (playlist != null)
        {
            _context.Playlists.Remove(playlist);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        return await _context.Playlists.AnyAsync(p => p.Url == url);
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _context.Playlists.CountAsync();
    }

    public async Task<int> GetSubscribedCountAsync()
    {
        return await _context.Playlists.CountAsync(p => p.IsSubscribed);
    }
}
