using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Channel entity operations
/// </summary>
public class ChannelRepository : IChannelRepository
{
    private readonly MakeItOfflineDbContext _context;

    public ChannelRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<Channel?> GetByIdAsync(int id)
    {
        return await _context.Channels
            .Include(c => c.Videos)
            .Include(c => c.Playlists)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Channel?> GetByUrlAsync(string url)
    {
        return await _context.Channels
            .FirstOrDefaultAsync(c => c.Url == url);
    }

    public async Task<Channel?> GetByChannelIdAsync(string channelId)
    {
        return await _context.Channels
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.ChannelId == channelId);
    }

    public async Task<IEnumerable<Channel>> GetAllAsync()
    {
        return await _context.Channels
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Channel>> GetSubscribedAsync()
    {
        return await _context.Channels
            .Where(c => c.IsSubscribed)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Channel>> GetDueForCheckAsync(int maxIntervalMinutes)
    {
        var cutoffTime = DateTime.UtcNow.AddMinutes(-maxIntervalMinutes);

        return await _context.Channels
            .Where(c => c.IsSubscribed &&
                       (c.LastChecked == null || c.LastChecked < cutoffTime))
            .OrderBy(c => c.LastChecked)
            .ToListAsync();
    }

    public async Task<Channel> AddAsync(Channel channel)
    {
        _context.Channels.Add(channel);
        await _context.SaveChangesAsync();
        return channel;
    }

    public async Task<Channel> UpdateAsync(Channel channel)
    {
        _context.Channels.Update(channel);
        await _context.SaveChangesAsync();
        return channel;
    }

    public async Task DeleteAsync(int id)
    {
        var channel = await _context.Channels.FindAsync(id);
        if (channel != null)
        {
            _context.Channels.Remove(channel);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        return await _context.Channels.AnyAsync(c => c.Url == url);
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _context.Channels.CountAsync();
    }

    public async Task<int> GetSubscribedCountAsync()
    {
        return await _context.Channels.CountAsync(c => c.IsSubscribed);
    }
}
