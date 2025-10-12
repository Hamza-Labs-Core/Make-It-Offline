using MakeItOffline.Avalonia.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.UI.Tests.Fixtures;

/// <summary>
/// Provides an in-memory SQLite database for integration tests.
/// Implements IDisposable to clean up after tests.
/// </summary>
public class DatabaseFixture : IDisposable
{
    public MakeItOfflineDbContext Context { get; private set; }

    public DatabaseFixture()
    {
        // Create in-memory database options
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        Context = new MakeItOfflineDbContext(options);

        // Open connection (required for in-memory SQLite)
        Context.Database.OpenConnection();

        // Create schema
        Context.Database.EnsureCreated();
    }

    /// <summary>
    /// Creates a new context with the same database connection.
    /// Use this to simulate separate service instances using the same DB.
    /// </summary>
    public MakeItOfflineDbContext CreateNewContext()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite(Context.Database.GetDbConnection())
            .Options;

        return new MakeItOfflineDbContext(options);
    }

    public void Dispose()
    {
        Context.Database.CloseConnection();
        Context.Dispose();
    }
}
