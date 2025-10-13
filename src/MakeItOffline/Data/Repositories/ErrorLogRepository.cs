using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

public class ErrorLogRepository : IErrorLogRepository
{
    private readonly MakeItOfflineDbContext _context;

    public ErrorLogRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<ErrorLog> AddAsync(ErrorLog errorLog)
    {
        _context.ErrorLogs.Add(errorLog);
        await _context.SaveChangesAsync();
        return errorLog;
    }

    public async Task<ErrorLog?> GetByIdAsync(int id)
    {
        return await _context.ErrorLogs
            .Include(e => e.Video)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<ErrorLog>> GetRecentAsync(int count = 100)
    {
        return await _context.ErrorLogs
            .Include(e => e.Video)
            .OrderByDescending(e => e.Timestamp)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<ErrorLog>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        return await _context.ErrorLogs
            .Include(e => e.Video)
            .Where(e => e.Timestamp >= startDate && e.Timestamp <= endDate)
            .OrderByDescending(e => e.Timestamp)
            .ToListAsync();
    }

    public async Task<List<ErrorLog>> GetByErrorCodeAsync(string errorCode)
    {
        return await _context.ErrorLogs
            .Include(e => e.Video)
            .Where(e => e.ErrorCode == errorCode)
            .OrderByDescending(e => e.Timestamp)
            .ToListAsync();
    }

    public async Task<List<ErrorLog>> GetBySeverityAsync(string severity)
    {
        return await _context.ErrorLogs
            .Include(e => e.Video)
            .Where(e => e.Severity == severity)
            .OrderByDescending(e => e.Timestamp)
            .ToListAsync();
    }

    public async Task<int> GetCountAsync()
    {
        return await _context.ErrorLogs.CountAsync();
    }

    public async Task<int> GetCountByCodeAsync(string errorCode)
    {
        return await _context.ErrorLogs
            .Where(e => e.ErrorCode == errorCode)
            .CountAsync();
    }

    public async Task DeleteOldErrorsAsync(DateTime olderThan)
    {
        var oldErrors = await _context.ErrorLogs
            .Where(e => e.Timestamp < olderThan)
            .ToListAsync();

        _context.ErrorLogs.RemoveRange(oldErrors);
        await _context.SaveChangesAsync();
    }

    public async Task<Dictionary<string, int>> GetErrorStatisticsAsync(DateTime since)
    {
        return await _context.ErrorLogs
            .Where(e => e.Timestamp >= since)
            .GroupBy(e => e.ErrorCode)
            .Select(g => new { ErrorCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ErrorCode, x => x.Count);
    }
}
