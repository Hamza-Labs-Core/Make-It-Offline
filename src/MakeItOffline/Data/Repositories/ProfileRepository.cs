using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for DownloadProfile entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class ProfileRepository : IProfileRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly ILogger<ProfileRepository>? _logger;

    public ProfileRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory, ILogger<ProfileRepository>? logger = null)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        _logger = logger;
    }

    public async Task<DownloadProfile?> GetByIdAsync(int id)
    {
        _logger?.LogDebug("Getting profile by ID: {ProfileId}", id);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profile = await context.DownloadProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            _logger?.LogInformation("Profile {ProfileId} retrieved: {Found}", id, profile != null);
            return profile;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting profile by ID: {ProfileId}", id);
            throw;
        }
    }

    public async Task<DownloadProfile?> GetByNameAsync(string name)
    {
        _logger?.LogDebug("Getting profile by name: {ProfileName}", name);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profile = await context.DownloadProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Name == name);

            _logger?.LogInformation("Profile '{ProfileName}' retrieved: {Found}", name, profile != null);
            return profile;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting profile by name: {ProfileName}", name);
            throw;
        }
    }

    public async Task<IEnumerable<DownloadProfile>> GetAllAsync()
    {
        _logger?.LogDebug("Getting all profiles");

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profiles = await context.DownloadProfiles
                .AsNoTracking()
                .OrderBy(p => p.IsBuiltIn ? 0 : 1)
                .ThenBy(p => p.Name)
                .ToListAsync();

            _logger?.LogInformation("Retrieved {Count} profiles", profiles.Count);
            return profiles;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting all profiles");
            throw;
        }
    }

    public async Task<IEnumerable<DownloadProfile>> GetActiveProfilesAsync()
    {
        _logger?.LogDebug("Getting active profiles");

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profiles = await context.DownloadProfiles
                .AsNoTracking()
                .OrderBy(p => p.IsBuiltIn ? 0 : 1)
                .ThenBy(p => p.Name)
                .ToListAsync();

            _logger?.LogInformation("Retrieved {Count} active profiles", profiles.Count);
            return profiles;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting active profiles");
            throw;
        }
    }

    public async Task<DownloadProfile?> GetDefaultProfileAsync()
    {
        _logger?.LogDebug("Getting default profile");

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profile = await context.DownloadProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IsDefault);

            _logger?.LogInformation("Default profile retrieved: {Found}", profile != null);
            return profile;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting default profile");
            throw;
        }
    }

    public async Task<IEnumerable<DownloadProfile>> GetBuiltInProfilesAsync()
    {
        _logger?.LogDebug("Getting built-in profiles");

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profiles = await context.DownloadProfiles
                .AsNoTracking()
                .Where(p => p.IsBuiltIn)
                .OrderBy(p => p.Name)
                .ToListAsync();

            _logger?.LogInformation("Retrieved {Count} built-in profiles", profiles.Count);
            return profiles;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting built-in profiles");
            throw;
        }
    }

    public async Task<IEnumerable<DownloadProfile>> GetCustomProfilesAsync()
    {
        _logger?.LogDebug("Getting custom profiles");

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profiles = await context.DownloadProfiles
                .AsNoTracking()
                .Where(p => !p.IsBuiltIn)
                .OrderBy(p => p.Name)
                .ToListAsync();

            _logger?.LogInformation("Retrieved {Count} custom profiles", profiles.Count);
            return profiles;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting custom profiles");
            throw;
        }
    }

    public async Task<DownloadProfile> AddAsync(DownloadProfile profile)
    {
        _logger?.LogDebug("Adding profile: {ProfileName}", profile.Name);

        try
        {
            profile.CreatedAt = DateTime.UtcNow;
            await using var context = await _contextFactory.CreateDbContextAsync();
            context.DownloadProfiles.Add(profile);
            await context.SaveChangesAsync();

            _logger?.LogInformation("Profile '{ProfileName}' added with ID: {ProfileId}", profile.Name, profile.Id);
            return profile;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error adding profile: {ProfileName}", profile.Name);
            throw;
        }
    }

    public async Task<DownloadProfile> UpdateAsync(DownloadProfile profile)
    {
        _logger?.LogDebug("Updating profile: {ProfileId} - {ProfileName}", profile.Id, profile.Name);

        try
        {
            profile.UpdatedAt = DateTime.UtcNow;
            await using var context = await _contextFactory.CreateDbContextAsync();
            context.DownloadProfiles.Update(profile);
            await context.SaveChangesAsync();

            _logger?.LogInformation("Profile '{ProfileName}' (ID: {ProfileId}) updated", profile.Name, profile.Id);
            return profile;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error updating profile: {ProfileId} - {ProfileName}", profile.Id, profile.Name);
            throw;
        }
    }

    public async Task DeleteAsync(int id)
    {
        _logger?.LogDebug("Deleting profile: {ProfileId}", id);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var profile = await context.DownloadProfiles.FindAsync(id);
            if (profile != null)
            {
                if (profile.IsBuiltIn)
                {
                    _logger?.LogWarning("Attempted to delete built-in profile: {ProfileId} - {ProfileName}", id, profile.Name);
                    throw new InvalidOperationException("Cannot delete built-in profiles");
                }

                context.DownloadProfiles.Remove(profile);
                await context.SaveChangesAsync();

                _logger?.LogInformation("Profile '{ProfileName}' (ID: {ProfileId}) deleted", profile.Name, id);
            }
            else
            {
                _logger?.LogWarning("Attempted to delete non-existent profile: {ProfileId}", id);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error deleting profile: {ProfileId}", id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(string name)
    {
        _logger?.LogDebug("Checking if profile exists: {ProfileName}", name);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var exists = await context.DownloadProfiles
                .AnyAsync(p => p.Name == name);

            _logger?.LogDebug("Profile '{ProfileName}' exists: {Exists}", name, exists);
            return exists;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error checking if profile exists: {ProfileName}", name);
            throw;
        }
    }

    public async Task SetDefaultProfileAsync(int profileId)
    {
        _logger?.LogDebug("Setting default profile: {ProfileId}", profileId);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            // Get the profile to set as default
            var profile = await context.DownloadProfiles.FindAsync(profileId);
            if (profile == null)
            {
                _logger?.LogWarning("Attempted to set non-existent profile as default: {ProfileId}", profileId);
                throw new InvalidOperationException($"Profile with ID {profileId} not found");
            }

            // Unset all existing defaults
            var currentDefaults = await context.DownloadProfiles
                .Where(p => p.IsDefault)
                .ToListAsync();

            foreach (var defaultProfile in currentDefaults)
            {
                defaultProfile.IsDefault = false;
                defaultProfile.UpdatedAt = DateTime.UtcNow;
            }

            // Set new default
            profile.IsDefault = true;
            profile.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync();

            _logger?.LogInformation("Profile '{ProfileName}' (ID: {ProfileId}) set as default", profile.Name, profileId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error setting default profile: {ProfileId}", profileId);
            throw;
        }
    }

    public async Task<int> GetUsageCountAsync(int profileId)
    {
        _logger?.LogDebug("Getting usage count for profile: {ProfileId}", profileId);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var channelCount = await context.Channels
                .CountAsync(c => c.DownloadProfileId == profileId);

            var playlistCount = await context.Playlists
                .CountAsync(p => p.DownloadProfileId == profileId);

            var totalCount = channelCount + playlistCount;

            _logger?.LogDebug("Profile {ProfileId} usage: {ChannelCount} channels, {PlaylistCount} playlists, {Total} total",
                profileId, channelCount, playlistCount, totalCount);

            return totalCount;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting usage count for profile: {ProfileId}", profileId);
            throw;
        }
    }
}
