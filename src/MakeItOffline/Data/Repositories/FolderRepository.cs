using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Folder entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class FolderRepository : IFolderRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public FolderRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Folder?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders
            .AsNoTracking()
            .Include(f => f.ParentFolder)
            .FirstOrDefaultAsync(f => f.Id == id);
    }

    public async Task<Folder?> GetByIdWithChildrenAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var folder = await context.Folders
            .AsNoTracking()
            .Include(f => f.ParentFolder)
            .Include(f => f.ChildFolders)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (folder != null)
        {
            await LoadChildrenRecursivelyAsync(folder);
        }

        return folder;
    }

    public async Task<IEnumerable<Folder>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Folder>> GetRootFoldersAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders
            .AsNoTracking()
            .Where(f => f.ParentFolderId == null)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Folder>> GetRootFoldersWithChildrenAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders
            .AsNoTracking()
            .Include(f => f.ChildFolders.OrderBy(c => c.SortOrder).ThenBy(c => c.Name))
            .Where(f => f.ParentFolderId == null)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Folder>> GetFolderTreeAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var rootFolders = await context.Folders
            .AsNoTracking()
            .Where(f => f.ParentFolderId == null)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync();

        foreach (var folder in rootFolders)
        {
            await LoadChildrenRecursivelyAsync(folder);
        }

        return rootFolders;
    }

    public async Task<IEnumerable<Folder>> GetChildFoldersAsync(int parentFolderId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders
            .AsNoTracking()
            .Where(f => f.ParentFolderId == parentFolderId)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync();
    }

    public async Task<Folder?> GetByNameAsync(string name, int? parentFolderId = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders
            .AsNoTracking()
            .Where(f => f.Name.ToLower() == name.ToLower() && f.ParentFolderId == parentFolderId)
            .FirstOrDefaultAsync();
    }

    public async Task<List<Folder>> GetFolderPathAsync(int folderId)
    {
        var path = new List<Folder>();
        var folder = await GetByIdAsync(folderId);

        while (folder != null)
        {
            path.Insert(0, folder);
            folder = folder.ParentFolderId.HasValue
                ? await GetByIdAsync(folder.ParentFolderId.Value)
                : null;
        }

        return path;
    }

    public async Task<IEnumerable<Folder>> GetAllDescendantsAsync(int folderId)
    {
        var descendants = new List<Folder>();
        var children = await GetChildFoldersAsync(folderId);

        foreach (var child in children)
        {
            descendants.Add(child);
            var childDescendants = await GetAllDescendantsAsync(child.Id);
            descendants.AddRange(childDescendants);
        }

        return descendants;
    }

    public async Task<Folder> AddAsync(Folder folder)
    {
        folder.CreatedAt = DateTime.UtcNow;

        if (folder.ParentFolderId.HasValue)
        {
            var children = await GetChildFoldersAsync(folder.ParentFolderId.Value);
            folder.SortOrder = children.Any() ? children.Max(f => f.SortOrder) + 1 : 0;
        }
        else
        {
            var rootFolders = await GetRootFoldersAsync();
            folder.SortOrder = rootFolders.Any() ? rootFolders.Max(f => f.SortOrder) + 1 : 0;
        }

        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Folders.Add(folder);
        await context.SaveChangesAsync();

        return folder;
    }

    public async Task<Folder> UpdateAsync(Folder folder)
    {
        folder.ModifiedAt = DateTime.UtcNow;
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Folders.Update(folder);
        await context.SaveChangesAsync();

        return folder;
    }

    public async Task DeleteAsync(int id, int? moveVideosToFolderId = null, bool deleteChildren = false)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var folder = await context.Folders
            .Include(f => f.ChildFolders)
            .Include(f => f.Videos)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (folder == null)
            return;

        if (deleteChildren)
        {
            var descendants = await GetAllDescendantsAsync(id);
            foreach (var descendant in descendants)
            {
                var childFolder = await context.Folders
                    .Include(f => f.Videos)
                    .FirstOrDefaultAsync(f => f.Id == descendant.Id);

                if (childFolder != null)
                {
                    foreach (var video in childFolder.Videos)
                    {
                        video.FolderId = moveVideosToFolderId;
                    }
                    context.Folders.Remove(childFolder);
                }
            }
        }
        else
        {
            foreach (var childFolder in folder.ChildFolders)
            {
                childFolder.ParentFolderId = folder.ParentFolderId;
            }
        }

        foreach (var video in folder.Videos)
        {
            video.FolderId = moveVideosToFolderId;
        }

        context.Folders.Remove(folder);
        await context.SaveChangesAsync();
    }

    public async Task<Folder> MoveAsync(int folderId, int? newParentFolderId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var folder = await context.Folders.FindAsync(folderId);
        if (folder == null)
            throw new InvalidOperationException($"Folder with ID {folderId} not found");

        if (newParentFolderId.HasValue)
        {
            var descendants = await GetAllDescendantsAsync(folderId);
            if (descendants.Any(d => d.Id == newParentFolderId.Value))
            {
                throw new InvalidOperationException("Cannot move a folder into one of its descendants");
            }

            var newParent = await GetByIdAsync(newParentFolderId.Value);
            if (newParent == null)
                throw new InvalidOperationException($"Parent folder with ID {newParentFolderId} not found");
        }

        folder.ParentFolderId = newParentFolderId;
        folder.ModifiedAt = DateTime.UtcNow;

        var siblings = newParentFolderId.HasValue
            ? await GetChildFoldersAsync(newParentFolderId.Value)
            : await GetRootFoldersAsync();

        folder.SortOrder = siblings.Any() ? siblings.Max(f => f.SortOrder) + 1 : 0;

        context.Folders.Update(folder);
        await context.SaveChangesAsync();

        return folder;
    }

    public async Task<bool> ExistsAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Folders.AnyAsync(f => f.Id == id);
    }

    public async Task<bool> NameExistsAsync(string name, int? parentFolderId = null, int? excludeFolderId = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var query = context.Folders
            .Where(f => f.Name.ToLower() == name.ToLower() && f.ParentFolderId == parentFolderId);

        if (excludeFolderId.HasValue)
        {
            query = query.Where(f => f.Id != excludeFolderId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<int> GetVideoCountAsync(int folderId, bool includeSubfolders = false)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (!includeSubfolders)
        {
            return await context.Videos.CountAsync(v => v.FolderId == folderId);
        }

        var folderIds = new List<int> { folderId };
        var descendants = await GetAllDescendantsAsync(folderId);
        folderIds.AddRange(descendants.Select(d => d.Id));

        return await context.Videos.CountAsync(v => v.FolderId != null && folderIds.Contains(v.FolderId.Value));
    }

    public async Task<long> GetTotalSizeAsync(int folderId, bool includeSubfolders = false)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (!includeSubfolders)
        {
            return await context.Videos
                .Where(v => v.FolderId == folderId && v.FileSizeBytes != null)
                .SumAsync(v => v.FileSizeBytes ?? 0);
        }

        var folderIds = new List<int> { folderId };
        var descendants = await GetAllDescendantsAsync(folderId);
        folderIds.AddRange(descendants.Select(d => d.Id));

        return await context.Videos
            .Where(v => v.FolderId != null && folderIds.Contains(v.FolderId.Value) && v.FileSizeBytes != null)
            .SumAsync(v => v.FileSizeBytes ?? 0);
    }

    public async Task<IEnumerable<Folder>> SearchAsync(string searchQuery)
    {
        if (string.IsNullOrWhiteSpace(searchQuery))
            return await GetAllAsync();

        await using var context = await _contextFactory.CreateDbContextAsync();
        var lowerQuery = searchQuery.ToLower();
        return await context.Folders
            .AsNoTracking()
            .Where(f => f.Name.ToLower().Contains(lowerQuery) ||
                       (f.Description != null && f.Description.ToLower().Contains(lowerQuery)))
            .OrderBy(f => f.Name)
            .ToListAsync();
    }

    public async Task UpdateSortOrdersAsync(Dictionary<int, int> folderSortOrders)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        foreach (var kvp in folderSortOrders)
        {
            var folder = await context.Folders.FindAsync(kvp.Key);
            if (folder != null)
            {
                folder.SortOrder = kvp.Value;
                folder.ModifiedAt = DateTime.UtcNow;
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task<Dictionary<int, int>> GetDirectVideoCountsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Videos
            .Where(v => v.FolderId != null)
            .GroupBy(v => v.FolderId!.Value)
            .Select(g => new { FolderId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.FolderId, g => g.Count);
    }

    public async Task SetExpandedAsync(int folderId, bool isExpanded)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await context.Folders
            .Where(f => f.Id == folderId)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.IsExpanded, isExpanded));
    }

    private async Task LoadChildrenRecursivelyAsync(Folder folder)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var children = await context.Folders
            .AsNoTracking()
            .Where(f => f.ParentFolderId == folder.Id)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync();

        folder.ChildFolders = children;

        foreach (var child in children)
        {
            await LoadChildrenRecursivelyAsync(child);
        }
    }
}
