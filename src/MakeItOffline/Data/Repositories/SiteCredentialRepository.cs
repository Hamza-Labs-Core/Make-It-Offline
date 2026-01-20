using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for SiteCredential entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class SiteCredentialRepository : ISiteCredentialRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public SiteCredentialRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<SiteCredential?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.SiteCredentials
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<SiteCredential?> GetByDomainAsync(string domain)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.SiteCredentials
            .AsNoTracking()
            .Where(c => c.SiteDomain == domain && c.IsEnabled)
            .OrderBy(c => c.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<SiteCredential>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.SiteCredentials
            .AsNoTracking()
            .OrderBy(c => c.SiteDomain)
            .ThenBy(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<SiteCredential>> GetEnabledAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.SiteCredentials
            .AsNoTracking()
            .Where(c => c.IsEnabled)
            .OrderBy(c => c.SiteDomain)
            .ThenBy(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<SiteCredential> AddAsync(SiteCredential credential)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.SiteCredentials.Add(credential);
        await context.SaveChangesAsync();
        return credential;
    }

    public async Task<SiteCredential> UpdateAsync(SiteCredential credential)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.SiteCredentials.Update(credential);
        await context.SaveChangesAsync();
        return credential;
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var credential = await context.SiteCredentials.FindAsync(id);
        if (credential != null)
        {
            context.SiteCredentials.Remove(credential);
            await context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsForDomainAsync(string domain)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.SiteCredentials
            .AnyAsync(c => c.SiteDomain == domain);
    }
}
