using System;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Queues the videos a check found, one by one on the check's VPN route: the Download All button of a check, and
/// schedules that download what they find.
/// </summary>
public sealed class FoundVideoQueuer
{
    private readonly IDownloadQueueManager _queue;
    private readonly Func<Action, Task> _onUi;
    private readonly ILoggerService _logger;

    public FoundVideoQueuer(IDownloadQueueManager queue, Func<Action, Task>? onUi = null)
    {
        _queue = queue;
        _onUi = onUi ?? UiThread.RunAsync;
        _logger = LoggerService.ForContext<FoundVideoQueuer>();
    }

    /// <summary>
    /// Queues the operation's found videos and says on it how many were queued. The found videos are cleared first,
    /// so pressing the button twice queues them once.
    /// </summary>
    /// <returns>How many were queued.</returns>
    public async Task<int> QueueAsync(OperationHistoryEntry entry)
    {
        string[] urls = [];
        var streams = 0;
        await _onUi(() =>
        {
            // Upcoming and live streams cannot be downloaded yet; the livestream watcher takes care of them
            var found = entry.FoundVideos.Where(v => !string.IsNullOrEmpty(v.Url)).ToList();
            streams = found.Count(v => v.IsWaitingLivestream);
            urls = found.Where(v => !v.IsWaitingLivestream).Select(v => v.Url!).ToArray();
            if (urls.Length == 0 && streams == 0)
                return;
            entry.ClearFoundVideos();
            entry.Description = $"Queueing {urls.Length} videos...";
        }).ConfigureAwait(false);

        if (streams > 0)
            _logger.LogInformation("Download All leaves out {Streams} livestreams that have not ended: {Title}", streams, entry.Title);

        if (urls.Length == 0)
        {
            if (streams > 0)
                await _onUi(() => entry.Description = $"Queued 0 of 0 videos{WaitingText(streams)}").ConfigureAwait(false);
            return 0;
        }

        // One at a time, because the queue's database work must not overlap
        var added = 0;
        foreach (var url in urls)
        {
            try
            {
                if (entry.VpnRoute == null)
                    await _queue.AddToQueueAsync(url).ConfigureAwait(false);
                else
                    await _queue.AddToQueueAsync(url, DownloadPriority.Normal, entry.VpnRoute).ConfigureAwait(false);
                added++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Event: {Event}, Data: {@Data}", LogEvents.DownloadFailed, new { Url = url, Error = ex.Message });
            }
        }

        await _onUi(() => entry.Description = $"Queued {added} of {urls.Length} videos{WaitingText(streams)}").ConfigureAwait(false);
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.BatchDownload,
            new { AddedCount = added, TotalCount = urls.Length, Operation = entry.OperationType, entry.Title, entry.VpnRoute });
        return added;
    }

    private static string WaitingText(int streams) => streams switch
    {
        0 => string.Empty,
        1 => "; 1 livestream is waiting (see Library → Livestreams)",
        _ => $"; {streams} livestreams are waiting (see Library → Livestreams)"
    };
}
