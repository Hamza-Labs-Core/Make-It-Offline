using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for DownloadRule entity operations
/// </summary>
public class DownloadRuleRepository : IDownloadRuleRepository
{
    private readonly MakeItOfflineDbContext _context;

    public DownloadRuleRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<DownloadRule?> GetByIdAsync(int id)
    {
        return await _context.DownloadRules
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<IEnumerable<DownloadRule>> GetAllAsync()
    {
        return await _context.DownloadRules
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<DownloadRule>> GetEnabledAsync()
    {
        return await _context.DownloadRules
            .Where(r => r.IsEnabled)
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<DownloadRule>> GetByPriorityAsync()
    {
        return await _context.DownloadRules
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<DownloadRule> AddAsync(DownloadRule rule)
    {
        _context.DownloadRules.Add(rule);
        await _context.SaveChangesAsync();
        return rule;
    }

    public async Task<DownloadRule> UpdateAsync(DownloadRule rule)
    {
        rule.UpdatedAt = DateTime.UtcNow;
        _context.DownloadRules.Update(rule);
        await _context.SaveChangesAsync();
        return rule;
    }

    public async Task DeleteAsync(int id)
    {
        var rule = await _context.DownloadRules.FindAsync(id);
        if (rule != null)
        {
            _context.DownloadRules.Remove(rule);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await _context.DownloadRules.AnyAsync(r => r.Name == name);
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _context.DownloadRules.CountAsync();
    }

    public async Task<int> GetEnabledCountAsync()
    {
        return await _context.DownloadRules.CountAsync(r => r.IsEnabled);
    }

    public async Task UpdateMatchStatisticsAsync(int id)
    {
        var rule = await _context.DownloadRules.FindAsync(id);
        if (rule != null)
        {
            rule.RecordMatch();
            await _context.SaveChangesAsync();
        }
    }
}
