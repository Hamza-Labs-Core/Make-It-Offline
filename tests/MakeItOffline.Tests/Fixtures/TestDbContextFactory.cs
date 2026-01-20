using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Data;

namespace MakeItOffline.Tests.Fixtures;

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
