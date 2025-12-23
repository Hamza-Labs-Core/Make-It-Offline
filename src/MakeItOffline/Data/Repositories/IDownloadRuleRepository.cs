using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for DownloadRule entity operations
/// </summary>
public interface IDownloadRuleRepository
{
    /// <summary>
    /// Get a download rule by ID
    /// </summary>
    Task<DownloadRule?> GetByIdAsync(int id);

    /// <summary>
    /// Get all download rules
    /// </summary>
    Task<IEnumerable<DownloadRule>> GetAllAsync();

    /// <summary>
    /// Get all enabled download rules ordered by priority (highest first)
    /// </summary>
    Task<IEnumerable<DownloadRule>> GetEnabledAsync();

    /// <summary>
    /// Get download rules ordered by priority (highest first)
    /// </summary>
    Task<IEnumerable<DownloadRule>> GetByPriorityAsync();

    /// <summary>
    /// Add a new download rule
    /// </summary>
    Task<DownloadRule> AddAsync(DownloadRule rule);

    /// <summary>
    /// Update an existing download rule
    /// </summary>
    Task<DownloadRule> UpdateAsync(DownloadRule rule);

    /// <summary>
    /// Delete a download rule
    /// </summary>
    Task DeleteAsync(int id);

    /// <summary>
    /// Check if a download rule exists by name
    /// </summary>
    Task<bool> ExistsByNameAsync(string name);

    /// <summary>
    /// Get count of all download rules
    /// </summary>
    Task<int> GetTotalCountAsync();

    /// <summary>
    /// Get count of enabled download rules
    /// </summary>
    Task<int> GetEnabledCountAsync();

    /// <summary>
    /// Update match statistics for a rule (LastMatchedAt, MatchCount)
    /// </summary>
    Task UpdateMatchStatisticsAsync(int id);
}
