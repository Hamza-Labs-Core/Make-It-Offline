using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for download queue persistence.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access during parallel downloads.
/// </summary>
public class DownloadQueueRepository : IDownloadQueueRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public DownloadQueueRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<DownloadQueueItem> AddAsync(DownloadQueueItem item)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.DownloadQueue.Add(item);
        await context.SaveChangesAsync();
        return item;
    }

    public async Task<DownloadQueueItem> UpdateAsync(DownloadQueueItem item)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.DownloadQueue.Update(item);
        await context.SaveChangesAsync();
        return item;
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var item = await context.DownloadQueue.FindAsync(id);
        if (item != null)
        {
            context.DownloadQueue.Remove(item);
            await context.SaveChangesAsync();
        }
    }

    public async Task<DownloadQueueItem?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .FirstOrDefaultAsync(q => q.Id == id);
    }

    public async Task<DownloadQueueItem?> GetByQueueIdAsync(Guid queueId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .FirstOrDefaultAsync(q => q.QueueId == queueId);
    }

    public async Task<List<DownloadQueueItem>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .OrderBy(q => q.QueuePosition)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetByStatusAsync(DownloadStatus status)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .Where(q => q.Status == status)
            .OrderBy(q => q.QueuePosition)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetQueuedItemsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .Where(q => q.Status == DownloadStatus.Queued || q.Status == DownloadStatus.Paused)
            .OrderByDescending(q => q.Priority)
            .ThenBy(q => q.QueuePosition)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetActiveItemsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .Where(q => q.Status == DownloadStatus.Downloading)
            .OrderBy(q => q.StartedDate)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetFailedItemsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .AsNoTracking()
            .Include(q => q.Video)
            .Where(q => q.Status == DownloadStatus.Failed)
            .OrderByDescending(q => q.CompletedDate)
            .ToListAsync();
    }

    public async Task<int> GetCountByStatusAsync(DownloadStatus status)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadQueue
            .Where(q => q.Status == status)
            .CountAsync();
    }

    public async Task UpdateQueuePositionsAsync(List<DownloadQueueItem> items)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        foreach (var item in items)
        {
            context.DownloadQueue.Update(item);
        }
        await context.SaveChangesAsync();
    }

    public async Task<int> GetNextQueuePositionAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var maxPosition = await context.DownloadQueue
            .MaxAsync(q => (int?)q.QueuePosition) ?? 0;
        return maxPosition + 1;
    }
}
