using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Channel entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class ChannelRepository : IChannelRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public ChannelRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Channel?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .Include(c => c.Videos)
            .Include(c => c.Playlists)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Channel?> GetByUrlAsync(string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Url == url);
    }

    public async Task<Channel?> GetByChannelIdAsync(string channelId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.ChannelId == channelId);
    }

    public async Task<IEnumerable<Channel>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Channel>> GetSubscribedAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .Where(c => c.IsSubscribed)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Channel>> GetDueForCheckAsync(int maxIntervalMinutes)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var cutoffTime = DateTime.UtcNow.AddMinutes(-maxIntervalMinutes);

        return await context.Channels
            .AsNoTracking()
            .Where(c => c.IsSubscribed &&
                       (c.LastChecked == null || c.LastChecked < cutoffTime))
            .OrderBy(c => c.LastChecked)
            .ToListAsync();
    }

    public async Task<Channel> AddAsync(Channel channel)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Channels.Add(channel);
        await context.SaveChangesAsync();
        return channel;
    }

    public async Task<Channel> UpdateAsync(Channel channel)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Entry(channel).State = EntityState.Modified;
        await context.SaveChangesAsync();
        return channel;
    }

    public async Task RecordCheckAsync(int id, DateTime checkedAt, string? error)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await context.Channels.Where(channel => channel.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(channel => channel.LastChecked, checkedAt)
            .SetProperty(channel => channel.LastCheckError, error));
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var channel = await context.Channels.FindAsync(id);
        if (channel != null)
        {
            context.Channels.Remove(channel);
            await context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels.AnyAsync(c => c.Url == url);
    }

    public async Task<int> GetTotalCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels.CountAsync();
    }

    public async Task<int> GetSubscribedCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels.CountAsync(c => c.IsSubscribed);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetVideoCountsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Videos
            .Where(v => v.ChannelId != null)
            .GroupBy(v => v.ChannelId!.Value)
            .Select(g => new { ChannelId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ChannelId, g => g.Count);
    }
}
