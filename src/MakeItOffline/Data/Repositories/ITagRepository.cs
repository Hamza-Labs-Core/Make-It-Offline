using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for Tag entity operations
/// Provides tag management with CRUD operations and video tagging functionality
/// </summary>
public interface ITagRepository
{
    /// <summary>
    /// Get a tag by its ID
    /// </summary>
    Task<Tag?> GetByIdAsync(int id);

    /// <summary>
    /// Get tag by ID with change tracking enabled for editing operations.
    /// </summary>
    Task<Tag?> GetByIdForEditAsync(int id);

    /// <summary>
    /// Get all tags
    /// </summary>
    Task<IEnumerable<Tag>> GetAllAsync();

    /// <summary>
    /// Get a tag by its name (case-insensitive)
    /// </summary>
    Task<Tag?> GetByNameAsync(string name);

    /// <summary>
    /// Search tags by name (case-insensitive partial match)
    /// Used for autocomplete functionality
    /// </summary>
    Task<IEnumerable<Tag>> SearchByNameAsync(string searchQuery, int limit = 10);

    /// <summary>
    /// Get all tags associated with a specific video
    /// </summary>
    Task<IEnumerable<Tag>> GetTagsForVideoAsync(int videoId);

    /// <summary>
    /// Add a new tag
    /// </summary>
    Task<Tag> AddAsync(Tag tag);

    /// <summary>
    /// Update an existing tag
    /// </summary>
    Task<Tag> UpdateAsync(Tag tag);

    /// <summary>
    /// Delete a tag by ID
    /// Removes the tag from all associated videos
    /// </summary>
    Task DeleteAsync(int id);

    /// <summary>
    /// Add a tag to a video (many-to-many relationship)
    /// </summary>
    Task AddTagToVideoAsync(int tagId, int videoId);

    /// <summary>
    /// Remove a tag from a video (many-to-many relationship)
    /// </summary>
    Task RemoveTagFromVideoAsync(int tagId, int videoId);

    /// <summary>
    /// Get the count of videos associated with a tag
    /// </summary>
    Task<int> GetVideoCountForTagAsync(int tagId);

    /// <summary>
    /// Get the most frequently used tags
    /// </summary>
    /// <param name="limit">Maximum number of tags to return</param>
    Task<IEnumerable<Tag>> GetMostUsedTagsAsync(int limit = 10);

    /// <summary>
    /// How many videos have each tag, by tag id. Tags no video has are left out.
    /// </summary>
    Task<Dictionary<int, int>> GetUsageCountsAsync();

    /// <summary>
    /// Check if a tag exists by ID
    /// </summary>
    Task<bool> ExistsAsync(int id);

    /// <summary>
    /// Check if a tag name exists (case-insensitive)
    /// </summary>
    Task<bool> NameExistsAsync(string name, int? excludeTagId = null);
}
