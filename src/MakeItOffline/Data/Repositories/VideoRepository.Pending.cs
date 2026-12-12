using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;
using PendingDownload = MakeItOffline.Avalonia.Models.PendingDownload;

namespace MakeItOffline.Avalonia.Data.Repositories;

public partial class VideoRepository
{
    private static IQueryable<Video> Pending(MakeItOfflineDbContext context) =>
        context.Videos.Where(v => v.Status != DownloadStatus.Complete && !v.IsMissing &&
            string.IsNullOrEmpty(v.FilePath) && !string.IsNullOrEmpty(v.Url) &&
            v.LiveStatus != VideoLiveStatus.Upcoming && v.LiveStatus != VideoLiveStatus.Live);

    public async Task<IReadOnlyDictionary<int, int>> GetPendingCountsAsync(bool playlists)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var pending = Pending(context);
        var ids = playlists
            ? pending.SelectMany(v => v.PlaylistVideos.Select(p => p.PlaylistId))
            : pending.Where(v => v.ChannelId != null).Select(v => v.ChannelId!.Value);
        return await ids.GroupBy(id => id).Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Id, g => g.Count);
    }

    public async Task<(int Pending, int Today, int ThisWeek)> GetSubscriptionVideoStatsAsync(System.DateTime today)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var pending = await Pending(context).CountAsync(v => (v.Channel != null && v.Channel.IsSubscribed) ||
            v.PlaylistVideos.Any(p => p.Playlist.IsSubscribed));
        var weekAgo = today.AddDays(-7);
        return (pending, await context.Videos.CountAsync(v => v.CreatedAt >= today),
            await context.Videos.CountAsync(v => v.CreatedAt >= weekAgo));
    }

    public async Task<IReadOnlyList<PendingDownload>> GetPendingDownloadsAsync(int? channelId, int? playlistId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var pending = Pending(context);
        var items = new List<PendingDownload>();
        // For a global run prefer the subscribed channel, then the first subscribed playlist by ID.
        if (playlistId == null)
            items.AddRange(await pending.Where(v => v.Channel != null && v.Channel.IsSubscribed &&
                    (channelId == null || v.ChannelId == channelId))
                .OrderByDescending(v => v.CreatedAt)
                .Select(v => new PendingDownload(v.Url, v.Channel!.VpnRoute, v.Channel.DownloadProfileId))
                .ToListAsync());
        if (channelId == null)
            items.AddRange(await pending.SelectMany(v => v.PlaylistVideos)
                .Where(p => p.Playlist.IsSubscribed && (playlistId == null || p.PlaylistId == playlistId))
                .OrderBy(p => p.PlaylistId).ThenBy(p => p.Position)
                .Select(p => new PendingDownload(p.Video.Url, p.Playlist.VpnRoute, p.Playlist.DownloadProfileId))
                .ToListAsync());
        return items.DistinctBy(item => item.Url).ToList();
    }
}
