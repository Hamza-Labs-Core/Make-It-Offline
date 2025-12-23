using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for SiteCredential entity operations
/// Handles CRUD operations for site authentication credentials
/// </summary>
public interface ISiteCredentialRepository
{
    /// <summary>
    /// Get a credential by its ID
    /// </summary>
    Task<SiteCredential?> GetByIdAsync(int id);

    /// <summary>
    /// Get credential for a specific site domain
    /// </summary>
    /// <param name="domain">Domain to search for (e.g., "youtube.com")</param>
    /// <returns>First enabled credential for the domain, or null if none exists</returns>
    Task<SiteCredential?> GetByDomainAsync(string domain);

    /// <summary>
    /// Get all credentials (enabled and disabled)
    /// </summary>
    Task<IEnumerable<SiteCredential>> GetAllAsync();

    /// <summary>
    /// Get only enabled credentials
    /// </summary>
    Task<IEnumerable<SiteCredential>> GetEnabledAsync();

    /// <summary>
    /// Add a new credential to the database
    /// </summary>
    Task<SiteCredential> AddAsync(SiteCredential credential);

    /// <summary>
    /// Update an existing credential
    /// </summary>
    Task<SiteCredential> UpdateAsync(SiteCredential credential);

    /// <summary>
    /// Delete a credential by ID
    /// </summary>
    Task DeleteAsync(int id);

    /// <summary>
    /// Check if a credential exists for a domain
    /// </summary>
    Task<bool> ExistsForDomainAsync(string domain);
}
