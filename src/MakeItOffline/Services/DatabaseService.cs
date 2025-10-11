using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using MakeItOffline.Avalonia.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing database initialization and migrations
/// </summary>
public class DatabaseService
{
    private readonly MakeItOfflineDbContext _context;
    private static bool _isOptimized = false;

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
        
        // Apply SQLite performance optimizations
        if (!_isOptimized)
        {
            await OptimizeDatabaseAsync();
            _isOptimized = true;
        }
    }
    
    /// <summary>
    /// Apply SQLite performance optimizations for large datasets
    /// </summary>
    private async Task OptimizeDatabaseAsync()
    {
        await using var connection = _context.Database.GetDbConnection() as SqliteConnection;
        if (connection == null) return;
        
        await connection.OpenAsync();
        
        // Enable Write-Ahead Logging (WAL) mode for better concurrent performance
        await using var walCommand = connection.CreateCommand();
        walCommand.CommandText = "PRAGMA journal_mode=WAL;";
        await walCommand.ExecuteNonQueryAsync();
        
        // Increase cache size for better query performance (10MB)
        await using var cacheCommand = connection.CreateCommand();
        cacheCommand.CommandText = "PRAGMA cache_size=-10000;";
        await cacheCommand.ExecuteNonQueryAsync();
        
        // Enable memory-mapped I/O for faster reads
        await using var mmapCommand = connection.CreateCommand();
        mmapCommand.CommandText = "PRAGMA mmap_size=268435456;";  // 256MB
        await mmapCommand.ExecuteNonQueryAsync();
        
        // Optimize for speed over durability (safe for local desktop app)
        await using var syncCommand = connection.CreateCommand();
        syncCommand.CommandText = "PRAGMA synchronous=NORMAL;";
        await syncCommand.ExecuteNonQueryAsync();
        
        // Analyze database for query optimizer
        await using var analyzeCommand = connection.CreateCommand();
        analyzeCommand.CommandText = "ANALYZE;";
        await analyzeCommand.ExecuteNonQueryAsync();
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
