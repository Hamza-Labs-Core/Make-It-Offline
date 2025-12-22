using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Collection entity
/// Provides data access for custom collections/playlists
/// </summary>
public class CollectionRepository : ICollectionRepository
{
    private readonly MakeItOfflineDbContext _context;

    public CollectionRepository(MakeItOfflineDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <inheritdoc/>
    public async Task<Collection?> GetByIdAsync(int id)
    {
        // Check if entity is already tracked to avoid conflicts
        var localEntry = _context.ChangeTracker.Entries<Collection>()
            .FirstOrDefault(e => e.Entity.Id == id);

        if (localEntry != null)
        {
            // Load navigation properties if not already loaded
            await _context.Entry(localEntry.Entity).Collection(c => c.Videos).LoadAsync();
            return localEntry.Entity;
        }

        return await _context.Collections
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Collection>> GetAllAsync()
    {
        return await _context.Collections
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<Collection> CreateAsync(string name, string? description = null, string? color = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Collection name cannot be null or whitespace.", nameof(name));
        }

        var collection = new Collection
        {
            Name = name.Trim(),
            Description = description?.Trim(),
            Color = color,
            CreatedAt = DateTime.UtcNow
        };

        _context.Collections.Add(collection);
        await _context.SaveChangesAsync();

        return collection;
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(Collection collection)
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }

        var existing = await _context.Collections.FindAsync(collection.Id);
        if (existing == null)
        {
            throw new DbUpdateConcurrencyException($"Collection with ID {collection.Id} not found.");
        }

        existing.Name = collection.Name;
        existing.Description = collection.Description;
        existing.Color = collection.Color;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(int id)
    {
        var collection = await _context.Collections.FindAsync(id);
        if (collection != null)
        {
            _context.Collections.Remove(collection);
            await _context.SaveChangesAsync();
        }
    }

    /// <inheritdoc/>
    public async Task AddVideoToCollectionAsync(int collectionId, int videoId)
    {
        var collection = await _context.Collections
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.Id == collectionId);

        if (collection == null)
        {
            throw new InvalidOperationException($"Collection with ID {collectionId} not found.");
        }

        var video = await _context.Videos.FindAsync(videoId);
        if (video == null)
        {
            throw new InvalidOperationException($"Video with ID {videoId} not found.");
        }

        if (!collection.Videos.Any(v => v.Id == videoId))
        {
            collection.Videos.Add(video);
            collection.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    /// <inheritdoc/>
    public async Task RemoveVideoFromCollectionAsync(int collectionId, int videoId)
    {
        var collection = await _context.Collections
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.Id == collectionId);

        if (collection != null)
        {
            var video = collection.Videos.FirstOrDefault(v => v.Id == videoId);
            if (video != null)
            {
                collection.Videos.Remove(video);
                collection.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Video>> GetVideosInCollectionAsync(int collectionId, int skip, int take)
    {
        var collection = await _context.Collections
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.Id == collectionId);

        if (collection == null)
        {
            return Enumerable.Empty<Video>();
        }

        return collection.Videos
            .Skip(skip)
            .Take(take)
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<int> GetVideoCountAsync(int collectionId)
    {
        var collection = await _context.Collections
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.Id == collectionId);

        return collection?.Videos.Count ?? 0;
    }
}
