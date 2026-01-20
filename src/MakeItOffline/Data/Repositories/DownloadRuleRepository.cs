using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for DownloadRule entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class DownloadRuleRepository : IDownloadRuleRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public DownloadRuleRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<DownloadRule?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<IEnumerable<DownloadRule>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules
            .AsNoTracking()
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<DownloadRule>> GetEnabledAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules
            .AsNoTracking()
            .Where(r => r.IsEnabled)
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<DownloadRule>> GetByPriorityAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules
            .AsNoTracking()
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<DownloadRule> AddAsync(DownloadRule rule)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.DownloadRules.Add(rule);
        await context.SaveChangesAsync();
        return rule;
    }

    public async Task<DownloadRule> UpdateAsync(DownloadRule rule)
    {
        rule.UpdatedAt = DateTime.UtcNow;
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.DownloadRules.Update(rule);
        await context.SaveChangesAsync();
        return rule;
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var rule = await context.DownloadRules.FindAsync(id);
        if (rule != null)
        {
            context.DownloadRules.Remove(rule);
            await context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules.AnyAsync(r => r.Name == name);
    }

    public async Task<int> GetTotalCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules.CountAsync();
    }

    public async Task<int> GetEnabledCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.DownloadRules.CountAsync(r => r.IsEnabled);
    }

    public async Task UpdateMatchStatisticsAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var rule = await context.DownloadRules.FindAsync(id);
        if (rule != null)
        {
            rule.RecordMatch();
            await context.SaveChangesAsync();
        }
    }
}
