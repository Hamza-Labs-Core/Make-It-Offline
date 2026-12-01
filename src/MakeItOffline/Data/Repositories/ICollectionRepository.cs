using System.Collections.Generic;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository interface for Collection entity operations
/// Manages custom collections/playlists of videos
/// </summary>
public interface ICollectionRepository
{
    /// <summary>
    /// Get a collection by ID
    /// </summary>
    /// <param name="id">Collection ID</param>
    /// <returns>Collection if found, null otherwise</returns>
    Task<Collection?> GetByIdAsync(int id);

    /// <summary>
    /// Get all collections ordered by name
    /// </summary>
    /// <returns>List of all collections</returns>
    Task<IEnumerable<Collection>> GetAllAsync();

    /// <summary>
    /// Create a new collection
    /// </summary>
    /// <param name="name">Collection name (required)</param>
    /// <param name="description">Optional description</param>
    /// <param name="color">Optional color in hex format (#RRGGBB)</param>
    /// <returns>Created collection</returns>
    /// <exception cref="System.ArgumentException">Thrown when name is null or whitespace</exception>
    Task<Collection> CreateAsync(string name, string? description = null, string? color = null);

    /// <summary>
    /// Update an existing collection
    /// </summary>
    /// <param name="collection">Collection to update</param>
    /// <returns>Task</returns>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException">Thrown when collection doesn't exist</exception>
    Task UpdateAsync(Collection collection);

    /// <summary>
    /// Delete a collection by ID
    /// Does not delete the videos in the collection, only the collection itself
    /// </summary>
    /// <param name="id">Collection ID</param>
    /// <returns>Task</returns>
    Task DeleteAsync(int id);

    /// <summary>
    /// Add a video to a collection
    /// </summary>
    /// <param name="collectionId">Collection ID</param>
    /// <param name="videoId">Video ID</param>
    /// <returns>Task</returns>
    /// <exception cref="System.InvalidOperationException">Thrown when collection or video doesn't exist</exception>
    Task AddVideoToCollectionAsync(int collectionId, int videoId);

    /// <summary>
    /// Remove a video from a collection
    /// Does not delete the video, only removes it from the collection
    /// </summary>
    /// <param name="collectionId">Collection ID</param>
    /// <param name="videoId">Video ID</param>
    /// <returns>Task</returns>
    Task RemoveVideoFromCollectionAsync(int collectionId, int videoId);

    /// <summary>
    /// Get all videos in a collection with pagination
    /// </summary>
    /// <param name="collectionId">Collection ID</param>
    /// <param name="skip">Number of records to skip</param>
    /// <param name="take">Number of records to take</param>
    /// <returns>List of videos in the collection</returns>
    Task<IEnumerable<Video>> GetVideosInCollectionAsync(int collectionId, int skip, int take);

    /// <summary>
    /// Get the total count of videos in a collection
    /// </summary>
    /// <param name="collectionId">Collection ID</param>
    /// <returns>Number of videos in the collection</returns>
    Task<int> GetVideoCountAsync(int collectionId);

    /// <summary>
    /// How many videos each collection holds, by collection id. Empty collections are left out.
    /// </summary>
    Task<Dictionary<int, int>> GetVideoCountsAsync();

    /// <summary>Whether another collection already has this name (any case).</summary>
    Task<bool> NameExistsAsync(string name, int? excludeCollectionId = null);
}
