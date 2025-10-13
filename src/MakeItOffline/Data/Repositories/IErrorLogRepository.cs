using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

public interface IErrorLogRepository
{
    Task<ErrorLog> AddAsync(ErrorLog errorLog);
    Task<ErrorLog?> GetByIdAsync(int id);
    Task<List<ErrorLog>> GetRecentAsync(int count = 100);
    Task<List<ErrorLog>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<ErrorLog>> GetByErrorCodeAsync(string errorCode);
    Task<List<ErrorLog>> GetBySeverityAsync(string severity);
    Task<int> GetCountAsync();
    Task<int> GetCountByCodeAsync(string errorCode);
    Task DeleteOldErrorsAsync(DateTime olderThan);
    Task<Dictionary<string, int>> GetErrorStatisticsAsync(DateTime since);
}
