using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.Extensions.Logging;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing download profiles with business logic
/// </summary>
public class ProfilesService
{
    private readonly IProfileRepository _profileRepository;
    private readonly ILogger<ProfilesService>? _logger;

    public ProfilesService(IProfileRepository profileRepository, ILogger<ProfilesService>? logger = null)
    {
        _profileRepository = profileRepository ?? throw new ArgumentNullException(nameof(profileRepository));
        _logger = logger;
    }

    /// <summary>
    /// Creates the built-in profiles that are missing. Safe to run at every startup.
    /// The default flag only says which profile pickers list first: a download uses a profile only when one is
    /// chosen for it, its channel or its playlist.
    /// </summary>
    public async Task InitializeDefaultProfilesAsync()
    {
        _logger?.LogInformation("Initializing default download profiles");

        try
        {
            // Matched by name: a user's own profile with a built-in's name is kept as it is, and that built-in is skipped
            var existingProfiles = (await _profileRepository.GetAllAsync()).ToList();
            var existingNames = existingProfiles
                .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.IsBuiltIn).First(), StringComparer.OrdinalIgnoreCase);

            var defaultProfiles = GetDefaultProfiles();
            var created = 0;

            foreach (var profile in defaultProfiles)
            {
                if (!existingNames.TryGetValue(profile.Name, out var existing))
                {
                    _logger?.LogInformation("Creating default profile: {ProfileName}", profile.Name);
                    await _profileRepository.AddAsync(profile);
                    created++;
                }
                else if (!existing.IsBuiltIn)
                {
                    _logger?.LogWarning("Built-in profile '{ProfileName}' was not created: the user's own profile {ProfileId} has that name and is kept",
                        profile.Name, existing.Id);
                }
            }

            _logger?.LogInformation("Built-in profiles: {Created} created, {Total} expected", created, defaultProfiles.Count);

            // Ensure at least one profile is marked as default
            var defaultProfile = await _profileRepository.GetDefaultProfileAsync();
            if (defaultProfile == null)
            {
                var allProfiles = await _profileRepository.GetAllAsync();
                var firstProfile = allProfiles.FirstOrDefault();
                if (firstProfile != null)
                {
                    _logger?.LogInformation("No default profile set, setting '{ProfileName}' as default", firstProfile.Name);
                    await _profileRepository.SetDefaultProfileAsync(firstProfile.Id);
                }
            }

            _logger?.LogInformation("Default profiles initialization complete");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error initializing default profiles");
            throw;
        }
    }

    /// <summary>
    /// Get all profiles
    /// </summary>
    public async Task<IEnumerable<DownloadProfile>> GetAllProfilesAsync()
    {
        _logger?.LogDebug("Getting all profiles");
        return await _profileRepository.GetAllAsync();
    }

    /// <summary>
    /// Get a profile by ID
    /// </summary>
    public async Task<DownloadProfile?> GetProfileByIdAsync(int id)
    {
        _logger?.LogDebug("Getting profile by ID: {ProfileId}", id);
        return await _profileRepository.GetByIdAsync(id);
    }

    /// <summary>
    /// Get the default profile
    /// </summary>
    public async Task<DownloadProfile?> GetDefaultProfileAsync()
    {
        _logger?.LogDebug("Getting default profile");
        return await _profileRepository.GetDefaultProfileAsync();
    }

    /// <summary>
    /// Get all custom (user-created) profiles
    /// </summary>
    public async Task<IEnumerable<DownloadProfile>> GetCustomProfilesAsync()
    {
        _logger?.LogDebug("Getting custom profiles");
        return await _profileRepository.GetCustomProfilesAsync();
    }

    /// <summary>
    /// How many channels and playlists use the profile
    /// </summary>
    public async Task<int> GetUsageCountAsync(int id)
    {
        _logger?.LogDebug("Getting usage count of profile: {ProfileId}", id);
        return await _profileRepository.GetUsageCountAsync(id);
    }

    /// <summary>
    /// Create a new profile
    /// </summary>
    public async Task<DownloadProfile> CreateProfileAsync(DownloadProfile profile)
    {
        _logger?.LogInformation("Creating new profile: {ProfileName}", profile.Name);

        try
        {
            // Validate profile
            ValidateProfile(profile);

            // Check if name already exists
            if (await _profileRepository.ExistsAsync(profile.Name))
            {
                _logger?.LogWarning("Profile name already exists: {ProfileName}", profile.Name);
                throw new InvalidOperationException($"A profile with the name '{profile.Name}' already exists");
            }

            // Ensure built-in flag is not set for new profiles
            profile.IsBuiltIn = false;

            // Add profile
            var created = await _profileRepository.AddAsync(profile);

            // If this is the only profile or marked as default, set it as default
            if (profile.IsDefault)
            {
                await _profileRepository.SetDefaultProfileAsync(created.Id);
            }

            _logger?.LogInformation("Profile '{ProfileName}' created successfully with ID: {ProfileId}", profile.Name, created.Id);
            return created;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error creating profile: {ProfileName}", profile.Name);
            throw;
        }
    }

    /// <summary>
    /// Update an existing profile
    /// </summary>
    public async Task<DownloadProfile> UpdateProfileAsync(DownloadProfile profile)
    {
        _logger?.LogInformation("Updating profile: {ProfileId} - {ProfileName}", profile.Id, profile.Name);

        try
        {
            // Validate profile
            ValidateProfile(profile);

            // Check if profile exists
            var existing = await _profileRepository.GetByIdAsync(profile.Id);
            if (existing == null)
            {
                _logger?.LogWarning("Attempted to update non-existent profile: {ProfileId}", profile.Id);
                throw new InvalidOperationException($"Profile with ID {profile.Id} not found");
            }

            // Prevent editing built-in profiles
            if (existing.IsBuiltIn)
            {
                _logger?.LogWarning("Attempted to edit built-in profile: {ProfileId} - {ProfileName}", profile.Id, profile.Name);
                throw new InvalidOperationException("Cannot edit built-in profiles. Clone the profile and modify the copy instead.");
            }

            // Check if name already exists (for a different profile)
            var existingByName = await _profileRepository.GetByNameAsync(profile.Name);
            if (existingByName != null && existingByName.Id != profile.Id)
            {
                _logger?.LogWarning("Profile name already exists: {ProfileName}", profile.Name);
                throw new InvalidOperationException($"A profile with the name '{profile.Name}' already exists");
            }

            // Update profile
            var updated = await _profileRepository.UpdateAsync(profile);

            // If marked as default, set it as default
            if (profile.IsDefault)
            {
                await _profileRepository.SetDefaultProfileAsync(profile.Id);
            }

            _logger?.LogInformation("Profile '{ProfileName}' (ID: {ProfileId}) updated successfully", profile.Name, profile.Id);
            return updated;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error updating profile: {ProfileId} - {ProfileName}", profile.Id, profile.Name);
            throw;
        }
    }

    /// <summary>
    /// Delete a profile
    /// </summary>
    public async Task DeleteProfileAsync(int id)
    {
        _logger?.LogInformation("Deleting profile: {ProfileId}", id);

        try
        {
            // Check if profile exists
            var profile = await _profileRepository.GetByIdAsync(id);
            if (profile == null)
            {
                _logger?.LogWarning("Attempted to delete non-existent profile: {ProfileId}", id);
                throw new InvalidOperationException($"Profile with ID {id} not found");
            }

            // Prevent deleting built-in profiles
            if (profile.IsBuiltIn)
            {
                _logger?.LogWarning("Attempted to delete built-in profile: {ProfileId} - {ProfileName}", id, profile.Name);
                throw new InvalidOperationException("Cannot delete built-in profiles");
            }

            // Check if profile is in use
            var usageCount = await _profileRepository.GetUsageCountAsync(id);
            if (usageCount > 0)
            {
                _logger?.LogWarning("Attempted to delete profile in use: {ProfileId} - {ProfileName} (used by {UsageCount} items)", id, profile.Name, usageCount);
                throw new InvalidOperationException($"Cannot delete profile '{profile.Name}' because it is used by {usageCount} channel(s) or playlist(s)");
            }

            // If this is the default profile, set another one as default
            if (profile.IsDefault)
            {
                var allProfiles = await _profileRepository.GetAllAsync();
                var otherProfile = allProfiles.FirstOrDefault(p => p.Id != id);
                if (otherProfile != null)
                {
                    _logger?.LogInformation("Deleted profile was default, setting '{ProfileName}' as new default", otherProfile.Name);
                    await _profileRepository.SetDefaultProfileAsync(otherProfile.Id);
                }
            }

            // Delete profile
            await _profileRepository.DeleteAsync(id);

            _logger?.LogInformation("Profile '{ProfileName}' (ID: {ProfileId}) deleted successfully", profile.Name, id);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error deleting profile: {ProfileId}", id);
            throw;
        }
    }

    /// <summary>
    /// Clone a profile to create a new custom profile
    /// </summary>
    public async Task<DownloadProfile> CloneProfileAsync(int sourceId, string newName)
    {
        _logger?.LogInformation("Cloning profile: {SourceId} to {NewName}", sourceId, newName);

        try
        {
            // Get source profile
            var source = await _profileRepository.GetByIdAsync(sourceId);
            if (source == null)
            {
                _logger?.LogWarning("Attempted to clone non-existent profile: {SourceId}", sourceId);
                throw new InvalidOperationException($"Profile with ID {sourceId} not found");
            }

            // Check if new name already exists
            if (await _profileRepository.ExistsAsync(newName))
            {
                _logger?.LogWarning("Clone name already exists: {NewName}", newName);
                throw new InvalidOperationException($"A profile with the name '{newName}' already exists");
            }

            // Clone profile
            var cloned = source.Clone(newName);

            // Add cloned profile
            var created = await _profileRepository.AddAsync(cloned);

            _logger?.LogInformation("Profile '{SourceName}' cloned to '{NewName}' with ID: {ProfileId}", source.Name, newName, created.Id);
            return created;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error cloning profile: {SourceId} to {NewName}", sourceId, newName);
            throw;
        }
    }

    /// <summary>
    /// Set a profile as the default
    /// </summary>
    public async Task SetDefaultProfileAsync(int id)
    {
        _logger?.LogInformation("Setting default profile: {ProfileId}", id);

        try
        {
            await _profileRepository.SetDefaultProfileAsync(id);
            _logger?.LogInformation("Profile {ProfileId} set as default", id);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error setting default profile: {ProfileId}", id);
            throw;
        }
    }

    /// <summary>
    /// Refuses a profile that <see cref="ProfileValidator"/> does not allow, with its message.
    /// </summary>
    private void ValidateProfile(DownloadProfile profile)
    {
        var problem = ProfileValidator.Validate(profile);
        if (problem != null)
        {
            _logger?.LogWarning("Profile '{ProfileName}' refused: {Problem}", profile.Name, problem);
            throw new ArgumentException(problem, nameof(profile));
        }
    }

    /// <summary>
    /// Get the list of default profiles to create
    /// </summary>
    private static List<DownloadProfile> GetDefaultProfiles()
    {
        var now = DateTime.UtcNow;

        return new List<DownloadProfile>
        {
            new DownloadProfile
            {
                Name = "Best Quality",
                Description = "Download the best available quality (video + audio)",
                VideoQuality = "best",
                Format = "mp4",
                EmbedMetadata = true,
                IsBuiltIn = true,
                IsDefault = true,
                CreatedAt = now
            },
            new DownloadProfile
            {
                Name = "1080p",
                Description = "Download in 1080p (Full HD)",
                VideoQuality = "1080",
                Format = "mp4",
                EmbedMetadata = true,
                IsBuiltIn = true,
                CreatedAt = now
            },
            new DownloadProfile
            {
                Name = "720p",
                Description = "Download in 720p (HD)",
                VideoQuality = "720",
                Format = "mp4",
                EmbedMetadata = true,
                IsBuiltIn = true,
                CreatedAt = now
            },
            new DownloadProfile
            {
                Name = "480p",
                Description = "Download in 480p (SD)",
                VideoQuality = "480",
                Format = "mp4",
                EmbedMetadata = true,
                IsBuiltIn = true,
                CreatedAt = now
            },
            new DownloadProfile
            {
                Name = "Audio Only (MP3)",
                Description = "Extract audio only in MP3 format (192 kbps)",
                AudioOnly = true,
                AudioFormat = "mp3",
                AudioQuality = "192",
                EmbedMetadata = true,
                IsBuiltIn = true,
                CreatedAt = now
            },
            new DownloadProfile
            {
                Name = "Audio Only (Best)",
                Description = "Extract audio only in best available quality",
                AudioOnly = true,
                EmbedMetadata = true,
                IsBuiltIn = true,
                CreatedAt = now
            }
        };
    }
}
