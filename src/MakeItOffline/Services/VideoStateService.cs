using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// What a user marks on videos in the Library, such as watched. Each call uses its own short-lived database context.
/// </summary>
public interface IVideoStateService
{
    /// <summary>
    /// Marks the videos watched or unwatched, as the player does. Unwatched keeps the position the player saved.
    /// Returns how many videos changed; unknown ids are skipped.
    /// </summary>
    Task<int> SetWatchedAsync(IReadOnlyCollection<int> videoIds, bool watched);
}

/// <inheritdoc />
public sealed class VideoStateService : IVideoStateService
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly ILoggerService _logger;

    public VideoStateService(IDbContextFactory<MakeItOfflineDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
        _logger = LoggerService.ForContext<VideoStateService>();
    }

    public async Task<int> SetWatchedAsync(IReadOnlyCollection<int> videoIds, bool watched)
    {
        var ids = videoIds.Distinct().ToList();
        _logger.LogInformation("Marking {Count} videos as {State}: {Ids}", ids.Count, watched ? "watched" : "unwatched", ids);
        if (ids.Count == 0)
            return 0;

        await using var context = await _contextFactory.CreateDbContextAsync();
        var known = await context.Videos.Where(v => ids.Contains(v.Id)).Select(v => v.Id).ToListAsync();
        var histories = await context.WatchHistories.Where(w => ids.Contains(w.VideoId)).ToDictionaryAsync(w => w.VideoId);
        var now = DateTime.UtcNow;
        var changed = 0;

        foreach (var id in known)
        {
            if (histories.TryGetValue(id, out var history))
            {
                if (history.IsWatched == watched)
                    continue;

                history.IsWatched = watched;
                history.LastWatchedAt = now;
                if (watched)
                    history.PercentComplete = 100;
                changed++;
            }
            else if (watched)
            {
                context.WatchHistories.Add(new WatchHistory
                {
                    VideoId = id,
                    IsWatched = true,
                    PercentComplete = 100,
                    LastWatchedAt = now,
                    CreatedAt = now
                });
                changed++;
            }
        }

        await context.SaveChangesAsync();
        _logger.LogInformation("Marked {Changed} of {Count} videos as {State} ({Unknown} not in the library)",
            changed, ids.Count, watched ? "watched" : "unwatched", ids.Count - known.Count);
        return changed;
    }
}
