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
        await _onUi(() =>
        {
            urls = entry.FoundVideos.Where(v => !string.IsNullOrEmpty(v.Url)).Select(v => v.Url!).ToArray();
            if (urls.Length == 0)
                return;
            entry.ClearFoundVideos();
            entry.Description = $"Queueing {urls.Length} videos...";
        }).ConfigureAwait(false);

        if (urls.Length == 0)
            return 0;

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

        await _onUi(() => entry.Description = $"Queued {added} of {urls.Length} videos").ConfigureAwait(false);
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.BatchDownload,
            new { AddedCount = added, TotalCount = urls.Length, Operation = entry.OperationType, entry.Title, entry.VpnRoute });
        return added;
    }
}
