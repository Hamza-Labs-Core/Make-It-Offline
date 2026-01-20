using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Data;

/// <summary>
/// Simple implementation of IDbContextFactory for design-time and fallback scenarios.
/// Creates new DbContext instances on demand.
/// </summary>
public class SimpleDbContextFactory : IDbContextFactory<MakeItOfflineDbContext>
{
    public MakeItOfflineDbContext CreateDbContext()
    {
        return new MakeItOfflineDbContext();
    }
}
