using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service interface for managing and evaluating download rules
/// </summary>
public interface IDownloadRuleService
{
    /// <summary>
    /// Evaluate all enabled rules against a video and execute matching rules
    /// Returns list of rule IDs that matched and executed
    /// </summary>
    Task<List<int>> EvaluateRulesAsync(Video video);

    /// <summary>
    /// Evaluate a specific rule against a video
    /// Returns true if the rule matches the video
    /// </summary>
    Task<bool> EvaluateRuleAsync(DownloadRule rule, Video video);

    /// <summary>
    /// Execute actions for a matching rule (queue download with specified settings)
    /// </summary>
    Task ExecuteRuleActionsAsync(DownloadRule rule, Video video);

    /// <summary>
    /// Create a new download rule
    /// </summary>
    Task<DownloadRule> CreateRuleAsync(DownloadRule rule);

    /// <summary>
    /// Update an existing download rule
    /// </summary>
    Task<DownloadRule> UpdateRuleAsync(DownloadRule rule);

    /// <summary>
    /// Delete a download rule
    /// </summary>
    Task DeleteRuleAsync(int ruleId);

    /// <summary>
    /// Get all download rules
    /// </summary>
    Task<IEnumerable<DownloadRule>> GetAllRulesAsync();

    /// <summary>
    /// Get enabled download rules ordered by priority
    /// </summary>
    Task<IEnumerable<DownloadRule>> GetEnabledRulesAsync();

    /// <summary>
    /// Get a download rule by ID
    /// </summary>
    Task<DownloadRule?> GetRuleByIdAsync(int ruleId);

    /// <summary>
    /// Get rule statistics
    /// </summary>
    Task<RuleStatistics> GetStatisticsAsync();
}

/// <summary>
/// Statistics for download rules
/// </summary>
public class RuleStatistics
{
    public int TotalRules { get; set; }
    public int EnabledRules { get; set; }
    public int DisabledRules { get; set; }
    public int TotalMatches { get; set; }
}
