using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Tag entity operations
/// Handles tag CRUD operations and many-to-many relationships with videos
/// </summary>
public class TagRepository : ITagRepository
{
    private readonly MakeItOfflineDbContext _context;

    public TagRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<Tag?> GetByIdAsync(int id)
    {
        return await _context.Tags
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    /// <summary>
    /// Get tag by ID with change tracking enabled for editing operations.
    /// </summary>
    public async Task<Tag?> GetByIdForEditAsync(int id)
    {
        // Check if entity is already tracked to avoid conflicts
        var localEntry = _context.ChangeTracker.Entries<Tag>()
            .FirstOrDefault(e => e.Entity.Id == id);

        if (localEntry != null)
        {
            return localEntry.Entity;
        }

        return await _context.Tags.FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<IEnumerable<Tag>> GetAllAsync()
    {
        return await _context.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<Tag?> GetByNameAsync(string name)
    {
        return await _context.Tags
            .AsNoTracking()
            .Where(t => t.Name.ToLower() == name.ToLower())
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Tag>> SearchByNameAsync(string searchQuery, int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(searchQuery))
        {
            return await _context.Tags
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Take(limit)
                .ToListAsync();
        }

        var lowerQuery = searchQuery.ToLower();
        return await _context.Tags
            .AsNoTracking()
            .Where(t => t.Name.ToLower().Contains(lowerQuery))
            .OrderBy(t => t.Name)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<IEnumerable<Tag>> GetTagsForVideoAsync(int videoId)
    {
        var video = await _context.Videos
            .AsNoTracking()
            .Include(v => v.Tags)
            .FirstOrDefaultAsync(v => v.Id == videoId);

        return video?.Tags.OrderBy(t => t.Name).ToList() ?? new List<Tag>();
    }

    public async Task<Tag> AddAsync(Tag tag)
    {
        tag.CreatedAt = DateTime.UtcNow;

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        return tag;
    }

    public async Task<Tag> UpdateAsync(Tag tag)
    {
        _context.Tags.Update(tag);
        await _context.SaveChangesAsync();

        return tag;
    }

    public async Task DeleteAsync(int id)
    {
        var tag = await _context.Tags
            .Include(t => t.Videos)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tag == null)
            return;

        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();
    }

    public async Task AddTagToVideoAsync(int tagId, int videoId)
    {
        var tag = await _context.Tags
            .Include(t => t.Videos)
            .FirstOrDefaultAsync(t => t.Id == tagId);

        var video = await _context.Videos
            .Include(v => v.Tags)
            .FirstOrDefaultAsync(v => v.Id == videoId);

        if (tag == null || video == null)
            return;

        if (!video.Tags.Any(t => t.Id == tagId))
        {
            video.Tags.Add(tag);
            await _context.SaveChangesAsync();
        }
    }

    public async Task RemoveTagFromVideoAsync(int tagId, int videoId)
    {
        var video = await _context.Videos
            .Include(v => v.Tags)
            .FirstOrDefaultAsync(v => v.Id == videoId);

        if (video == null)
            return;

        var tagToRemove = video.Tags.FirstOrDefault(t => t.Id == tagId);
        if (tagToRemove != null)
        {
            video.Tags.Remove(tagToRemove);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<int> GetVideoCountForTagAsync(int tagId)
    {
        var tag = await _context.Tags
            .AsNoTracking()
            .Include(t => t.Videos)
            .FirstOrDefaultAsync(t => t.Id == tagId);

        return tag?.Videos.Count ?? 0;
    }

    public async Task<IEnumerable<Tag>> GetMostUsedTagsAsync(int limit = 10)
    {
        return await _context.Tags
            .AsNoTracking()
            .Include(t => t.Videos)
            .OrderByDescending(t => t.Videos.Count)
            .ThenBy(t => t.Name)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Tags.AnyAsync(t => t.Id == id);
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeTagId = null)
    {
        var query = _context.Tags
            .Where(t => t.Name.ToLower() == name.ToLower());

        if (excludeTagId.HasValue)
        {
            query = query.Where(t => t.Id != excludeTagId.Value);
        }

        return await query.AnyAsync();
    }
}
