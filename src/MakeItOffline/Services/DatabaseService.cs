using System.IO;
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
    private readonly string _databasePath;
    private static bool _isOptimized = false;

    public DatabaseService()
        : this(null)
    {
    }

    public DatabaseService(string? customDatabasePath)
    {
        if (string.IsNullOrWhiteSpace(customDatabasePath))
        {
            _databasePath = MakeItOfflineDbContext.DatabasePath;
            _context = new MakeItOfflineDbContext();
        }
        else
        {
            _databasePath = customDatabasePath;
            var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
                .UseSqlite($"Data Source={_databasePath}")
                .Options;
            _context = new MakeItOfflineDbContext(options);
        }
    }

    /// <summary>
    /// Initialize the database, creating it if it doesn't exist
    /// </summary>
    public async Task InitializeAsync()
    {
        // Ensure database is created and migrations are applied
        // Use ConfigureAwait(false) to prevent deadlock when called with .Wait()
        await _context.Database.MigrateAsync().ConfigureAwait(false);

        // Fix missing columns due to broken migration history
        await AddMissingColumnsAsync().ConfigureAwait(false);

        // Apply SQLite performance optimizations
        if (!_isOptimized)
        {
            await OptimizeDatabaseAsync().ConfigureAwait(false);
            _isOptimized = true;
        }
    }

    /// <summary>
    /// Add missing columns that weren't included in migrations due to snapshot corruption.
    /// This is a pragmatic fix - each ALTER TABLE is wrapped in try/catch to handle "already exists" gracefully.
    /// </summary>
    private async Task AddMissingColumnsAsync()
    {
        await using var connection = _context.Database.GetDbConnection() as SqliteConnection;
        if (connection == null) return;

        await connection.OpenAsync().ConfigureAwait(false);

        // List of columns that may be missing due to broken migrations
        var alterStatements = new[]
        {
            // Video table - missing columns
            "ALTER TABLE Videos ADD COLUMN ThumbnailFilePath TEXT NULL",
            "ALTER TABLE Videos ADD COLUMN ArchivePath TEXT NULL",
            "ALTER TABLE Videos ADD COLUMN IsArchived INTEGER NOT NULL DEFAULT 0",
            "ALTER TABLE Videos ADD COLUMN ArchivedAt TEXT NULL",

            // Channel table - missing columns
            "ALTER TABLE Channels ADD COLUMN ThumbnailFilePath TEXT NULL",
        };

        foreach (var sql in alterStatements)
        {
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 1) // "duplicate column name"
            {
                // Column already exists, ignore
            }
        }
    }

    /// <summary>
    /// Apply SQLite performance optimizations for large datasets
    /// </summary>
    private async Task OptimizeDatabaseAsync()
    {
        await using var connection = _context.Database.GetDbConnection() as SqliteConnection;
        if (connection == null) return;

        await connection.OpenAsync().ConfigureAwait(false);

        // Enable Write-Ahead Logging (WAL) mode for better concurrent performance
        await using var walCommand = connection.CreateCommand();
        walCommand.CommandText = "PRAGMA journal_mode=WAL;";
        await walCommand.ExecuteNonQueryAsync().ConfigureAwait(false);

        // Increase cache size for better query performance (10MB)
        await using var cacheCommand = connection.CreateCommand();
        cacheCommand.CommandText = "PRAGMA cache_size=-10000;";
        await cacheCommand.ExecuteNonQueryAsync().ConfigureAwait(false);

        // Enable memory-mapped I/O for faster reads
        await using var mmapCommand = connection.CreateCommand();
        mmapCommand.CommandText = "PRAGMA mmap_size=268435456;";  // 256MB
        await mmapCommand.ExecuteNonQueryAsync().ConfigureAwait(false);

        // Optimize for speed over durability (safe for local desktop app)
        await using var syncCommand = connection.CreateCommand();
        syncCommand.CommandText = "PRAGMA synchronous=NORMAL;";
        await syncCommand.ExecuteNonQueryAsync().ConfigureAwait(false);

        // Analyze database for query optimizer
        await using var analyzeCommand = connection.CreateCommand();
        analyzeCommand.CommandText = "ANALYZE;";
        await analyzeCommand.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Get the database file path
    /// </summary>
    public string GetDatabasePath()
    {
        return _databasePath;
    }

    /// <summary>
    /// Check if database exists
    /// </summary>
    public Task<bool> DatabaseExistsAsync()
    {
        return Task.FromResult(File.Exists(_databasePath));
    }
}
