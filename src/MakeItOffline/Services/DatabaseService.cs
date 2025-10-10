using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing database initialization and migrations
/// </summary>
public class DatabaseService
{
    private readonly MakeItOfflineDbContext _context;

    public DatabaseService()
    {
        _context = new MakeItOfflineDbContext();
    }

    /// <summary>
    /// Initialize the database, creating it if it doesn't exist
    /// </summary>
    public async Task InitializeAsync()
    {
        // Ensure database is created and migrations are applied
        await _context.Database.MigrateAsync();
    }

    /// <summary>
    /// Get the database file path
    /// </summary>
    public string GetDatabasePath()
    {
        return MakeItOfflineDbContext.DatabasePath;
    }

    /// <summary>
    /// Check if database exists
    /// </summary>
    public async Task<bool> DatabaseExistsAsync()
    {
        return await _context.Database.CanConnectAsync();
    }
}
