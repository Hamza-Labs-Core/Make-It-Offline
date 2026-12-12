using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Data.Repositories;

/// <summary>
/// Repository implementation for Channel entity operations.
/// Uses DbContextFactory to create short-lived DbContext instances per operation
/// for thread-safe concurrent access.
/// </summary>
public class ChannelRepository : IChannelRepository
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;

    public ChannelRepository(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Channel?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .Include(c => c.Videos)
            .Include(c => c.Playlists)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Channel?> GetByUrlAsync(string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Url == url);
    }

    public async Task<Channel?> GetByChannelIdAsync(string channelId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .Include(c => c.Videos)
            .FirstOrDefaultAsync(c => c.ChannelId == channelId);
    }

    public async Task<Channel?> FindExistingAsync(string? channelId, string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (!string.IsNullOrWhiteSpace(channelId))
        {
            var byId = await context.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.ChannelId == channelId);
            if (byId != null)
                return byId;
        }

        // Addresses are compared in their plain form, which SQL cannot do; only the addresses are read
        var key = Services.SubscriptionUrls.Key(url);
        var addresses = await context.Channels.AsNoTracking()
            .Select(c => new { c.Id, c.Url, c.ExtraUrls })
            .ToListAsync();
        var match = addresses.FirstOrDefault(c =>
            Channel.ParseUrls(c.Url + "\n" + c.ExtraUrls).Any(u => Services.SubscriptionUrls.Key(u) == key));
        return match == null ? null : await context.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == match.Id);
    }

    public async Task SaveManyAsync(IReadOnlyCollection<Channel> added, IReadOnlyCollection<Channel> changed)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Channels.AddRange(added);
        foreach (var channel in changed)
            context.Entry(channel).State = EntityState.Modified;
        await context.SaveChangesAsync();
    }

    public async Task<IEnumerable<Channel>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Channel>> GetSubscribedAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels
            .AsNoTracking()
            .Include(c => c.DownloadProfile)
            .Where(c => c.IsSubscribed)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task SetDownloadProfileAsync(int channelId, int? profileId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (profileId is int id && !await context.DownloadProfiles.AnyAsync(profile => profile.Id == id))
            throw new ArgumentException($"The download profile {id} does not exist; it may have been deleted.", nameof(profileId));

        // Only this column: the folder, addresses and route are never touched
        var changed = await context.Channels
            .Where(item => item.Id == channelId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.DownloadProfileId, profileId));
        if (changed == 0)
            throw new InvalidOperationException($"Channel not found: ID {channelId}");
    }

    public async Task SetDownloadFolderAsync(int channelId, string? downloadFolder)
    {
        var normalized = string.IsNullOrWhiteSpace(downloadFolder) ? null : downloadFolder.Trim();
        await using var context = await _contextFactory.CreateDbContextAsync();
        var changed = await context.Channels
            .Where(item => item.Id == channelId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.DownloadFolder, normalized));
        if (changed == 0)
            throw new InvalidOperationException($"Channel not found: ID {channelId}");
    }

    public async Task SetVpnRouteAsync(int channelId, string? vpnRoute)
    {
        var normalized = string.IsNullOrWhiteSpace(vpnRoute) ? null : vpnRoute.Trim();
        await using var context = await _contextFactory.CreateDbContextAsync();
        var changed = await context.Channels
            .Where(item => item.Id == channelId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.VpnRoute, normalized));
        if (changed == 0)
            throw new InvalidOperationException($"Channel not found: ID {channelId}");
    }

    public async Task UpdateMediaPathsAsync(int channelId, string? thumbnailFilePath, string? bannerFilePath)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var channel = await context.Channels.FirstOrDefaultAsync(c => c.Id == channelId);
        if (channel == null)
            return;

        var modified = false;
        if (!string.IsNullOrWhiteSpace(thumbnailFilePath) && channel.ThumbnailFilePath != thumbnailFilePath)
        {
            channel.ThumbnailFilePath = thumbnailFilePath;
            modified = true;
        }

        if (!string.IsNullOrWhiteSpace(bannerFilePath) && channel.BannerFilePath != bannerFilePath)
        {
            channel.BannerFilePath = bannerFilePath;
            modified = true;
        }

        if (modified)
            await context.SaveChangesAsync();
    }

    public async Task<Models.ChannelStatistics> GetChannelStatisticsAsync(int channelId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var channelInfo = await context.Channels
            .AsNoTracking()
            .Where(c => c.Id == channelId)
            .Select(c => new { c.SubscriberCount, c.LastChecked })
            .FirstOrDefaultAsync();

        var videos = await context.Videos
            .AsNoTracking()
            .Where(v => v.ChannelId == channelId)
            .Select(v => new
            {
                v.Id,
                v.Status,
                v.IsMissing,
                v.IsFavorite,
                v.FileSizeBytes,
                v.DurationSeconds,
                v.Duration
            })
            .ToListAsync();

        var watchedCount = await (
            from wh in context.WatchHistories.AsNoTracking()
            join v in context.Videos.AsNoTracking() on wh.VideoId equals v.Id
            where v.ChannelId == channelId && wh.IsWatched
            select wh.VideoId
        ).Distinct().CountAsync();

        var totalVideos = videos.Count;
        var downloadedCount = 0;
        var pendingCount = 0;
        var missingCount = 0;
        var favoritesCount = 0;
        long totalSizeBytes = 0;
        long totalDurationSeconds = 0;

        foreach (var v in videos)
        {
            if (v.Status == Models.Data.DownloadStatus.Complete)
                downloadedCount++;
            else
                pendingCount++;

            if (v.IsMissing)
                missingCount++;

            if (v.IsFavorite)
                favoritesCount++;

            if (v.FileSizeBytes is > 0)
                totalSizeBytes += v.FileSizeBytes.Value;

            if (v.DurationSeconds is > 0)
                totalDurationSeconds += v.DurationSeconds.Value;
            else if (v.Duration is { } d && d > TimeSpan.Zero)
                totalDurationSeconds += (long)Math.Floor(d.TotalSeconds);
        }

        return new Models.ChannelStatistics
        {
            ChannelId = channelId,
            TotalVideos = totalVideos,
            DownloadedCount = downloadedCount,
            PendingCount = pendingCount,
            MissingCount = missingCount,
            FavoritesCount = favoritesCount,
            WatchedCount = watchedCount,
            TotalSizeBytes = totalSizeBytes,
            TotalDurationSeconds = totalDurationSeconds,
            SubscriberCount = channelInfo?.SubscriberCount,
            LastChecked = channelInfo?.LastChecked
        };
    }

    public async Task<IEnumerable<Channel>> GetDueForCheckAsync(int maxIntervalMinutes)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var cutoffTime = DateTime.UtcNow.AddMinutes(-maxIntervalMinutes);

        return await context.Channels
            .AsNoTracking()
            .Where(c => c.IsSubscribed &&
                       (c.LastChecked == null || c.LastChecked < cutoffTime))
            .OrderBy(c => c.LastChecked)
            .ToListAsync();
    }

    public async Task<Channel> AddAsync(Channel channel)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Channels.Add(channel);
        await context.SaveChangesAsync();
        return channel;
    }

    public async Task<Channel> UpdateAsync(Channel channel)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.Entry(channel).State = EntityState.Modified;
        // The profile is changed only by SetDownloadProfileAsync: a channel read before it was chosen (e.g. by the
        // background fetch of its name) must not put the old one back
        context.Entry(channel).Property(item => item.DownloadProfileId).IsModified = false;
        await context.SaveChangesAsync();
        return channel;
    }

    public async Task RecordCheckAsync(int id, DateTime checkedAt, string? error)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await context.Channels.Where(channel => channel.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(channel => channel.LastChecked, checkedAt)
            .SetProperty(channel => channel.LastCheckError, error));
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var channel = await context.Channels.FindAsync(id);
        if (channel != null)
        {
            context.Channels.Remove(channel);
            await context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string url)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels.AnyAsync(c => c.Url == url);
    }

    public async Task<int> GetTotalCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels.CountAsync();
    }

    public async Task<int> GetSubscribedCountAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Channels.CountAsync(c => c.IsSubscribed);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetVideoCountsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Videos
            .Where(v => v.ChannelId != null)
            .GroupBy(v => v.ChannelId!.Value)
            .Select(g => new { ChannelId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ChannelId, g => g.Count);
    }
}
