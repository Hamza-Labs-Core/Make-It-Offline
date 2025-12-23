using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for SiteCredential entity operations
/// Handles database CRUD operations for site authentication credentials
/// </summary>
public class SiteCredentialRepository : ISiteCredentialRepository
{
    private readonly MakeItOfflineDbContext _context;

    public SiteCredentialRepository(MakeItOfflineDbContext context)
    {
        _context = context;
    }

    public async Task<SiteCredential?> GetByIdAsync(int id)
    {
        return await _context.SiteCredentials
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<SiteCredential?> GetByDomainAsync(string domain)
    {
        return await _context.SiteCredentials
            .AsNoTracking()
            .Where(c => c.SiteDomain == domain && c.IsEnabled)
            .OrderBy(c => c.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<SiteCredential>> GetAllAsync()
    {
        return await _context.SiteCredentials
            .AsNoTracking()
            .OrderBy(c => c.SiteDomain)
            .ThenBy(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<SiteCredential>> GetEnabledAsync()
    {
        return await _context.SiteCredentials
            .AsNoTracking()
            .Where(c => c.IsEnabled)
            .OrderBy(c => c.SiteDomain)
            .ThenBy(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<SiteCredential> AddAsync(SiteCredential credential)
    {
        _context.SiteCredentials.Add(credential);
        await _context.SaveChangesAsync();
        return credential;
    }

    public async Task<SiteCredential> UpdateAsync(SiteCredential credential)
    {
        var entry = _context.Entry(credential);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
        {
            _context.SiteCredentials.Update(credential);
        }
        else
        {
            entry.State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        }
        await _context.SaveChangesAsync();
        return credential;
    }

    public async Task DeleteAsync(int id)
    {
        var credential = await _context.SiteCredentials.FindAsync(id);
        if (credential != null)
        {
            _context.SiteCredentials.Remove(credential);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsForDomainAsync(string domain)
    {
        return await _context.SiteCredentials
            .AnyAsync(c => c.SiteDomain == domain);
    }
}
