using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for ScheduledDownload entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access during background timer operations.
/// </summary>
public class ScheduledDownloadRepository : IScheduledDownloadRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public ScheduledDownloadRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<ScheduledDownload?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads
            .AsNoTracking()
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<IEnumerable<ScheduledDownload>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads
            .AsNoTracking()
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledDownload>> GetEnabledAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads
            .AsNoTracking()
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .Where(s => s.IsEnabled)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledDownload>> GetDueSchedulesAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var now = DateTime.UtcNow;
        return await context.ScheduledDownloads
            .AsNoTracking()
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .Where(s => s.IsEnabled && s.NextRunTime <= now)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledDownload>> GetByChannelIdAsync(int channelId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads
            .AsNoTracking()
            .Include(s => s.Channel)
            .Include(s => s.DownloadProfile)
            .Where(s => s.ChannelId == channelId)
            .OrderBy(s => s.NextRunTime)
            .ToListAsync();
    }

    public async Task<ScheduledDownload> AddAsync(ScheduledDownload schedule)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.ScheduledDownloads.Add(schedule);
        await context.SaveChangesAsync();
        return schedule;
    }

    public async Task<ScheduledDownload> UpdateAsync(ScheduledDownload schedule)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        schedule.UpdatedAt = DateTime.UtcNow;

        // Only the schedule: its channel and profile, loaded for display, must not overwrite their newer data
        var channel = schedule.Channel;
        var profile = schedule.DownloadProfile;
        schedule.Channel = null;
        schedule.DownloadProfile = null;
        try
        {
            context.Entry(schedule).State = EntityState.Modified;
            await context.SaveChangesAsync();
        }
        finally
        {
            schedule.Channel = channel?.Id == schedule.ChannelId ? channel : null;
            schedule.DownloadProfile = profile?.Id == schedule.DownloadProfileId ? profile : null;
        }

        return schedule;
    }

    public async Task UpdateNextRunTimeAsync(int id, DateTime nextRunTime)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var schedule = await context.ScheduledDownloads.FindAsync(id);
        if (schedule != null)
        {
            schedule.NextRunTime = nextRunTime;
            schedule.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();
        }
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var schedule = await context.ScheduledDownloads.FindAsync(id);
        if (schedule != null)
        {
            context.ScheduledDownloads.Remove(schedule);
            await context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads.AnyAsync(s => s.Name == name);
    }

    public async Task<int> GetTotalCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads.CountAsync();
    }

    public async Task<int> GetEnabledCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.ScheduledDownloads.CountAsync(s => s.IsEnabled);
    }
}
