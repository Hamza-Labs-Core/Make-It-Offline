using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Data;

/// <summary>
/// An index the Library's filters need on a table that existing databases already have.
/// </summary>
public sealed record LibraryIndex(string Name, string Sql);

/// <summary>
/// Adds the indexes the Library's filters need, on start, after <see cref="SchemaRepair"/>. Schema repair adds
/// indexes only together with a new table, so indexes on existing tables are added here. Every statement only
/// creates what is missing, so this can run on every start.
/// </summary>
public sealed class LibraryIndexSetup
{
    /// <summary>
    /// The indexes this adds. The migrations made some of them, but databases whose tables were added by
    /// <see cref="SchemaRepair"/> may lack them.
    /// </summary>
    public static IReadOnlyList<LibraryIndex> Indexes { get; } =
    [
        // Library folders: the videos of one folder
        new("IX_Videos_FolderId", "CREATE INDEX IF NOT EXISTS \"IX_Videos_FolderId\" ON \"Videos\" (\"FolderId\")"),
        new("IX_Folders_ParentFolderId", "CREATE INDEX IF NOT EXISTS \"IX_Folders_ParentFolderId\" ON \"Folders\" (\"ParentFolderId\")"),

        // Watched and unwatched: one history row per video
        new("IX_WatchHistories_VideoId", "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WatchHistories_VideoId\" ON \"WatchHistories\" (\"VideoId\")"),

        // New, watch later and bookmarks: the system views and their counts
        new("IX_Videos_IsNew_NewSince", "CREATE INDEX IF NOT EXISTS \"IX_Videos_IsNew_NewSince\" ON \"Videos\" (\"IsNew\", \"NewSince\")"),
        new("IX_Videos_IsWatchLater_WatchLaterSince", "CREATE INDEX IF NOT EXISTS \"IX_Videos_IsWatchLater_WatchLaterSince\" ON \"Videos\" (\"IsWatchLater\", \"WatchLaterSince\")"),
        new("IX_Videos_IsBookmarked_BookmarkedAt", "CREATE INDEX IF NOT EXISTS \"IX_Videos_IsBookmarked_BookmarkedAt\" ON \"Videos\" (\"IsBookmarked\", \"BookmarkedAt\")")
    ];

    private readonly MakeItOfflineDbContext _context;
    private readonly ILoggerService _logger;

    public LibraryIndexSetup(MakeItOfflineDbContext context)
    {
        _context = context;
        _logger = LoggerService.ForContext<LibraryIndexSetup>();
    }

    /// <summary>Adds what is missing and returns the names of what was added.</summary>
    public async Task<IReadOnlyList<string>> RunAsync()
    {
        var watch = Stopwatch.StartNew();
        var created = new List<string>();
        await _context.Database.OpenConnectionAsync().ConfigureAwait(false);
        try
        {
            var connection = (SqliteConnection)_context.Database.GetDbConnection();
            foreach (var index in Indexes)
            {
                if (await ExistsAsync(connection, index.Name).ConfigureAwait(false))
                {
                    continue;
                }

                try
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText = index.Sql;
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                    created.Add(index.Name);
                    _logger.LogInformation("Added to the database: index {Index}", index.Name);
                }
                catch (SqliteException ex)
                {
                    // A missing index only makes the Library slower; the app starts without it
                    _logger.LogWarning("Could not add the index {Index}: {Error}", index.Name, ex.Message);
                }
            }
        }
        finally
        {
            await _context.Database.CloseConnectionAsync().ConfigureAwait(false);
        }

        _logger.LogInformation("Library indexes checked in {Elapsed} ms: {Created} added, {Total} in all",
            watch.ElapsedMilliseconds, created.Count, Indexes.Count);
        return created;
    }

    private static async Task<bool> ExistsAsync(SqliteConnection connection, string name)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = $name";
        command.Parameters.AddWithValue("$name", name);
        return Convert.ToInt64(await command.ExecuteScalarAsync().ConfigureAwait(false)) > 0;
    }
}
