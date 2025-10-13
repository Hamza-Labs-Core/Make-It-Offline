using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Search;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing saved searches with database persistence
/// </summary>
public class SavedSearchService
{
    private readonly MakeItOfflineDbContext _dbContext;
    private readonly ILoggerService _logger;

    public SavedSearchService(MakeItOfflineDbContext? dbContext = null, ILoggerService? logger = null)
    {
        _logger = logger ?? LoggerService.ForContext<SavedSearchService>();
        _dbContext = dbContext ?? new MakeItOfflineDbContext();

        _logger.LogDebug("SavedSearchService initialized with database persistence");
    }

    /// <summary>
    /// Load all saved searches from database
    /// </summary>
    public async Task<List<SavedSearch>> LoadAsync()
    {
        try
        {
            var searches = await _dbContext.SavedSearches
                .AsNoTracking()
                .OrderByDescending(s => s.IsFavorite)
                .ThenByDescending(s => s.LastUsedAt ?? s.CreatedAt)
                .ToListAsync();

            _logger.LogInformation("Loaded {Count} saved searches from database", searches.Count);
            return searches;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load saved searches from database");
            return new List<SavedSearch>();
        }
    }

    /// <summary>
    /// Get all saved searches (ordered by favorite and last used)
    /// </summary>
    public List<SavedSearch> GetAll()
    {
        try
        {
            return _dbContext.SavedSearches
                .AsNoTracking()
                .OrderByDescending(s => s.IsFavorite)
                .ThenByDescending(s => s.LastUsedAt ?? s.CreatedAt)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all saved searches");
            return new List<SavedSearch>();
        }
    }

    /// <summary>
    /// Get a saved search by ID
    /// </summary>
    public async Task<SavedSearch?> GetByIdAsync(int id)
    {
        try
        {
            return await _dbContext.SavedSearches
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get saved search by ID: {Id}", id);
            return null;
        }
    }

    /// <summary>
    /// Add a new saved search
    /// </summary>
    public async Task<SavedSearch> AddAsync(SavedSearch search)
    {
        if (string.IsNullOrWhiteSpace(search.Name))
        {
            throw new ArgumentException("Search name cannot be empty", nameof(search));
        }

        try
        {
            search.CreatedAt = DateTime.Now;
            _dbContext.SavedSearches.Add(search);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Added new saved search: {Name}", search.Name);
            return search;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add saved search: {Name}", search.Name);
            throw;
        }
    }

    /// <summary>
    /// Update an existing saved search
    /// </summary>
    public async Task<SavedSearch> UpdateAsync(SavedSearch search)
    {
        try
        {
            var existing = await _dbContext.SavedSearches.FindAsync(search.Id);
            if (existing == null)
            {
                throw new ArgumentException($"Saved search with ID {search.Id} not found", nameof(search));
            }

            _dbContext.Entry(existing).CurrentValues.SetValues(search);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Updated saved search: {Name}", search.Name);
            return search;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update saved search: {Id}", search.Id);
            throw;
        }
    }

    /// <summary>
    /// Delete a saved search
    /// </summary>
    public async Task DeleteAsync(int id)
    {
        try
        {
            var search = await _dbContext.SavedSearches.FindAsync(id);
            if (search != null)
            {
                _dbContext.SavedSearches.Remove(search);
                await _dbContext.SaveChangesAsync();
                _logger.LogInformation("Deleted saved search: {Name}", search.Name);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete saved search: {Id}", id);
            throw;
        }
    }

    /// <summary>
    /// Mark a search as used (updates last used date and use count)
    /// </summary>
    public async Task MarkAsUsedAsync(int id)
    {
        try
        {
            var search = await _dbContext.SavedSearches.FindAsync(id);
            if (search != null)
            {
                search.LastUsedAt = DateTime.Now;
                search.UseCount++;
                await _dbContext.SaveChangesAsync();
                _logger.LogDebug("Marked search as used: {Name} (use count: {UseCount})", search.Name, search.UseCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to mark search as used: {Id}", id);
        }
    }

    /// <summary>
    /// Toggle favorite status of a saved search
    /// </summary>
    public async Task ToggleFavoriteAsync(int id)
    {
        try
        {
            var search = await _dbContext.SavedSearches.FindAsync(id);
            if (search != null)
            {
                search.IsFavorite = !search.IsFavorite;
                await _dbContext.SaveChangesAsync();
                _logger.LogDebug("Toggled favorite for search: {Name} (favorite: {IsFavorite})", search.Name, search.IsFavorite);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to toggle favorite: {Id}", id);
        }
    }

    /// <summary>
    /// Check if a search with the same name already exists
    /// </summary>
    public bool Exists(string name)
    {
        try
        {
            return _dbContext.SavedSearches.Any(s => s.Name!.ToLower() == name.ToLower());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check if saved search exists: {Name}", name);
            return false;
        }
    }
}
