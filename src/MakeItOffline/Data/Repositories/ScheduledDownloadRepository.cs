using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for ScheduledDownload entity operations
/// </summary>
public class ScheduledDownloadRepository : IScheduledDownloadRepository
{
    private readonly MakeItOfflineDbContext _context;

    public ScheduledDownloadRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<ScheduledDownload?> GetByIdAsync(int id)
    {
        return await _context.ScheduledDownloads
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<IEnumerable<ScheduledDownload>> GetAllAsync()
    {
        return await _context.ScheduledDownloads
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledDownload>> GetEnabledAsync()
    {
        return await _context.ScheduledDownloads
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .Where(s => s.IsEnabled)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledDownload>> GetDueSchedulesAsync()
    {
        var now = DateTime.UtcNow;
        return await _context.ScheduledDownloads
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .Where(s => s.IsEnabled && s.NextRunTime <= now)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledDownload>> GetByChannelIdAsync(int channelId)
    {
        return await _context.ScheduledDownloads
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .Where(s => s.ChannelId == channelId)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<ScheduledDownload> AddAsync(ScheduledDownload schedule)
    {
        _context.ScheduledDownloads.Add(schedule);
        await _context.SaveChangesAsync();
        return schedule;
    }

    public async Task<ScheduledDownload> UpdateAsync(ScheduledDownload schedule)
    {
        schedule.UpdatedAt = DateTime.UtcNow;
        _context.ScheduledDownloads.Update(schedule);
        await _context.SaveChangesAsync();
        return schedule;
    }

    public async Task UpdateNextRunTimeAsync(int id, DateTime nextRunTime)
    {
        var schedule = await _context.ScheduledDownloads.FindAsync(id);
        if (schedule != null)
        {
            schedule.NextRunTime = nextRunTime;
            schedule.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task DeleteAsync(int id)
    {
        var schedule = await _context.ScheduledDownloads.FindAsync(id);
        if (schedule != null)
        {
            _context.ScheduledDownloads.Remove(schedule);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await _context.ScheduledDownloads.AnyAsync(s => s.Name == name);
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _context.ScheduledDownloads.CountAsync();
    }

    public async Task<int> GetEnabledCountAsync()
    {
        return await _context.ScheduledDownloads.CountAsync(s => s.IsEnabled);
    }
}
