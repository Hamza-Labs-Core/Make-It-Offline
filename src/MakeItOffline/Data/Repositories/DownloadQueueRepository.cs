using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for download queue persistence
/// </summary>
public class DownloadQueueRepository : IDownloadQueueRepository
{
    private readonly MakeItOfflineDbContext _context;

    public DownloadQueueRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<DownloadQueueItem> AddAsync(DownloadQueueItem item)
    {
        _context.DownloadQueue.Add(item);
        await _context.SaveChangesAsync();
        return item;
    }

    public async Task<DownloadQueueItem> UpdateAsync(DownloadQueueItem item)
    {
        _context.DownloadQueue.Update(item);
        await _context.SaveChangesAsync();
        return item;
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _context.DownloadQueue.FindAsync(id);
        if (item != null)
        {
            _context.DownloadQueue.Remove(item);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<DownloadQueueItem?> GetByIdAsync(int id)
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .FirstOrDefaultAsync(q => q.Id == id);
    }

    public async Task<DownloadQueueItem?> GetByQueueIdAsync(Guid queueId)
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .FirstOrDefaultAsync(q => q.QueueId == queueId);
    }

    public async Task<List<DownloadQueueItem>> GetAllAsync()
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .OrderBy(q => q.QueuePosition)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetByStatusAsync(DownloadStatus status)
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .Where(q => q.Status == status)
            .OrderBy(q => q.QueuePosition)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetQueuedItemsAsync()
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .Where(q => q.Status == DownloadStatus.Queued || q.Status == DownloadStatus.Paused)
            .OrderByDescending(q => q.Priority)
            .ThenBy(q => q.QueuePosition)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetActiveItemsAsync()
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .Where(q => q.Status == DownloadStatus.Downloading)
            .OrderBy(q => q.StartedDate)
            .ToListAsync();
    }

    public async Task<List<DownloadQueueItem>> GetFailedItemsAsync()
    {
        return await _context.DownloadQueue
            .Include(q => q.Video)
            .Where(q => q.Status == DownloadStatus.Failed)
            .OrderByDescending(q => q.CompletedDate)
            .ToListAsync();
    }

    public async Task<int> GetCountByStatusAsync(DownloadStatus status)
    {
        return await _context.DownloadQueue
            .Where(q => q.Status == status)
            .CountAsync();
    }

    public async Task UpdateQueuePositionsAsync(List<DownloadQueueItem> items)
    {
        foreach (var item in items)
        {
            _context.DownloadQueue.Update(item);
        }
        await _context.SaveChangesAsync();
    }

    public async Task<int> GetNextQueuePositionAsync()
    {
        var maxPosition = await _context.DownloadQueue
            .MaxAsync(q => (int?)q.QueuePosition) ?? 0;
        return maxPosition + 1;
    }
}
