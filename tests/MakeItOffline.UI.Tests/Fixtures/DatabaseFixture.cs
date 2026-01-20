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
    private readonly DbContextOptions<MakeItOfflineDbContext> _sharedOptions;

    public DatabaseFixture()
    {
        // Create in-memory database options
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        _sharedOptions = options;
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

    /// <summary>
    /// Creates a context factory for a new context with the same database connection.
    /// Use this for services that require IDbContextFactory.
    /// </summary>
    public IDbContextFactory<MakeItOfflineDbContext> CreateContextFactory()
    {
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite(Context.Database.GetDbConnection())
            .Options;

        return new TestDbContextFactory(options);
    }

    public void Dispose()
    {
        Context.Database.CloseConnection();
        Context.Dispose();
    }
}

/// <summary>
/// A test implementation of IDbContextFactory that creates contexts from provided options.
/// Used for unit testing services that require IDbContextFactory.
/// </summary>
public class TestDbContextFactory : IDbContextFactory<MakeItOfflineDbContext>
{
    private readonly DbContextOptions<MakeItOfflineDbContext> _options;

    public TestDbContextFactory(DbContextOptions<MakeItOfflineDbContext> options)
    {
        _options = options;
    }

    public MakeItOfflineDbContext CreateDbContext()
    {
        return new MakeItOfflineDbContext(_options);
    }
}
