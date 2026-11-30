using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Data;

/// <summary>
/// Removes a channel or playlist from the library: its entry and its video entries. Files on disk are
/// never touched.
/// </summary>
public sealed class LibraryRemoval
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly ILoggerService _logger;

    public LibraryRemoval(IDbContextFactory<MakeItOfflineDbContext> contextFactory, ILoggerService logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    /// <summary>Removes the channel and every video entry of it. Returns how many video entries went.</summary>
    public async Task<int> RemoveChannelAsync(int channelId, CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var name = await context.Channels.Where(c => c.Id == channelId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);
        if (name == null)
            return 0;

        var videos = await context.Videos.Where(v => v.ChannelId == channelId).ExecuteDeleteAsync(cancellationToken);
        await context.ChannelPlaylists.Where(cp => cp.ChannelId == channelId).ExecuteDeleteAsync(cancellationToken);
        await context.Playlists.Where(p => p.ChannelId == channelId).ExecuteUpdateAsync(
            setters => setters.SetProperty(p => p.ChannelId, (int?)null), cancellationToken);
        await context.Channels.Where(c => c.Id == channelId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Removed channel from library: ChannelId={ChannelId}, Name={Name}, VideoEntries={Videos} (files kept)",
            channelId, name, videos);
        return videos;
    }

    /// <summary>
    /// Removes the playlist and the video entries that belonged only to it; videos of a channel stay with
    /// their channel. Returns how many video entries went.
    /// </summary>
    public async Task<int> RemovePlaylistAsync(int playlistId, CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var name = await context.Playlists.Where(p => p.Id == playlistId).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken);
        if (name == null)
            return 0;

        var onlyHere = await context.PlaylistVideos
            .Where(pv => pv.PlaylistId == playlistId && pv.Video.ChannelId == null &&
                         !context.PlaylistVideos.Any(other => other.VideoId == pv.VideoId && other.PlaylistId != playlistId))
            .Select(pv => pv.VideoId)
            .ToListAsync(cancellationToken);
        await context.PlaylistVideos.Where(pv => pv.PlaylistId == playlistId).ExecuteDeleteAsync(cancellationToken);
        await context.ChannelPlaylists.Where(cp => cp.PlaylistId == playlistId).ExecuteDeleteAsync(cancellationToken);
        var videos = await context.Videos.Where(v => onlyHere.Contains(v.Id)).ExecuteDeleteAsync(cancellationToken);
        await context.Playlists.Where(p => p.Id == playlistId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Removed playlist from library: PlaylistId={PlaylistId}, Name={Name}, VideoEntries={Videos} (files kept)",
            playlistId, name, videos);
        return videos;
    }
}
