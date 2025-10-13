using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for DownloadProfile entity operations
/// </summary>
public interface IProfileRepository
{
    /// <summary>
    /// Get a profile by its ID
    /// </summary>
    Task<DownloadProfile?> GetByIdAsync(int id);

    /// <summary>
    /// Get a profile by its name
    /// </summary>
    Task<DownloadProfile?> GetByNameAsync(string name);

    /// <summary>
    /// Get all profiles
    /// </summary>
    Task<IEnumerable<DownloadProfile>> GetAllAsync();

    /// <summary>
    /// Get all active (non-deleted) profiles
    /// </summary>
    Task<IEnumerable<DownloadProfile>> GetActiveProfilesAsync();

    /// <summary>
    /// Get the default profile
    /// </summary>
    Task<DownloadProfile?> GetDefaultProfileAsync();

    /// <summary>
    /// Get all built-in profiles
    /// </summary>
    Task<IEnumerable<DownloadProfile>> GetBuiltInProfilesAsync();

    /// <summary>
    /// Get all custom (user-created) profiles
    /// </summary>
    Task<IEnumerable<DownloadProfile>> GetCustomProfilesAsync();

    /// <summary>
    /// Add a new profile
    /// </summary>
    Task<DownloadProfile> AddAsync(DownloadProfile profile);

    /// <summary>
    /// Update an existing profile
    /// </summary>
    Task<DownloadProfile> UpdateAsync(DownloadProfile profile);

    /// <summary>
    /// Delete a profile by ID
    /// </summary>
    Task DeleteAsync(int id);

    /// <summary>
    /// Check if a profile with the given name exists
    /// </summary>
    Task<bool> ExistsAsync(string name);

    /// <summary>
    /// Set a profile as the default (and unset all others)
    /// </summary>
    Task SetDefaultProfileAsync(int profileId);

    /// <summary>
    /// Get the count of profiles using this profile (channels + playlists)
    /// </summary>
    Task<int> GetUsageCountAsync(int profileId);
}
