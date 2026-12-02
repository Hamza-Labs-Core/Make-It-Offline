using System;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Checks one channel or playlist as its own operation, the same way for the Subscriptions screen, schedules and
/// anything else: live output in a terminal and on the operation, found videos kept on the operation with the
/// channel's VPN route, and the result in its description.
/// </summary>
public sealed class ChannelCheckRunner : IChannelCheckRunner
{
    private readonly ISubscriptionService _subscriptions;
    private readonly IOperationsHistoryService _history;
    private readonly Func<string, ICheckTerminal> _openTerminal;
    private readonly Func<Action, Task> _onUi;
    private readonly ILoggerService _logger;

    public ChannelCheckRunner(ISubscriptionService subscriptions)
        : this(subscriptions, null)
    {
    }

    /// <param name="history">Where the operation is listed; the app's Queue by default.</param>
    /// <param name="openTerminal">Opens a terminal for the output; a pooled terminal by default.</param>
    /// <param name="onUi">Changes what the screen shows; on the UI thread by default.</param>
    internal ChannelCheckRunner(
        ISubscriptionService subscriptions,
        IOperationsHistoryService? history,
        Func<string, ICheckTerminal>? openTerminal = null,
        Func<Action, Task>? onUi = null)
    {
        _subscriptions = subscriptions;
        _history = history ?? OperationsHistoryService.Instance;
        _logger = LoggerService.ForContext<ChannelCheckRunner>();
        _openTerminal = openTerminal ?? OpenPooledTerminal;
        _onUi = onUi ?? UiThread.RunAsync;
    }

    /// <summary>The operation's title: "Check Seeded channel", "Check Seeded channel (scheduled)".</summary>
    public static string Title(string name, CheckTrigger trigger) => trigger switch
    {
        CheckTrigger.Schedule => $"Check {name} (scheduled)",
        CheckTrigger.Startup => $"Check {name} (at startup)",
        _ => $"Check {name}"
    };

    public async Task<ChannelCheckRun> CheckChannelAsync(int channelId, CheckTrigger trigger)
    {
        var channel = await _subscriptions.GetChannelByIdAsync(channelId).ConfigureAwait(false);
        var name = channel?.Name ?? $"channel {channelId}";
        return await RunAsync(name, trigger, channel != null, channel?.VpnRoute,
            output => _subscriptions.CheckChannelForNewVideosStreamingAsync(channelId, output),
            (result, error) => LogChecked(LogEvents.ChannelChecked, result, error, new
            {
                ChannelId = channelId,
                ChannelName = name,
                Trigger = trigger,
                NewVideosFound = result.NewVideos.Count,
                ExistingSkipped = result.ExistingVideosSkipped,
                TotalEntries = result.TotalEntriesFound,
                result.Success,
                Error = result.ErrorMessage
            }),
            count => new { ChannelId = channelId, Count = count }).ConfigureAwait(false);
    }

    public async Task<ChannelCheckRun> CheckPlaylistAsync(int playlistId, CheckTrigger trigger)
    {
        var playlist = await _subscriptions.GetPlaylistByIdAsync(playlistId).ConfigureAwait(false);
        var name = playlist?.Name ?? $"playlist {playlistId}";
        return await RunAsync(name, trigger, playlist != null, playlist?.VpnRoute,
            output => _subscriptions.CheckPlaylistForNewVideosStreamingAsync(playlistId, output),
            (result, error) => LogChecked(LogEvents.PlaylistChecked, result, error, new
            {
                PlaylistId = playlistId,
                PlaylistName = name,
                Trigger = trigger,
                NewVideosFound = result.NewVideos.Count,
                ExistingSkipped = result.ExistingVideosSkipped,
                TotalEntries = result.TotalEntriesFound,
                result.Success,
                Error = result.ErrorMessage
            }),
            count => new { PlaylistId = playlistId, Count = count }).ConfigureAwait(false);
    }

    private async Task<ChannelCheckRun> RunAsync(
        string name,
        CheckTrigger trigger,
        bool exists,
        string? vpnRoute,
        Func<Action<string>, Task<ChannelCheckResult>> check,
        Action<ChannelCheckResult, Exception?> logChecked,
        Func<int, object> foundData)
    {
        _logger.LogInformation("Check started: {Name}, Trigger={Trigger}", name, trigger);
        var operation = _history.AddOperation(OperationType.Check, Title(name, trigger), "Checking for new videos...");
        if (!exists)
        {
            const string gone = "It is no longer in the library";
            var missing = new ChannelCheckResult { Success = false, ErrorMessage = gone };
            logChecked(missing, null);
            await _onUi(() =>
            {
                operation.AppendOutput($"[ERROR] {gone}");
                operation.Description = $"Failed: {gone}";
            }).ConfigureAwait(false);
            _history.Complete(operation, OperationStatus.Failed, gone);
            return new ChannelCheckRun(operation, missing);
        }

        var terminal = _openTerminal($"Check: {name}");
        try
        {
            var result = await Task.Run(() => check(line =>
            {
                terminal.Write(line);
                operation.AppendOutput(line);
            })).ConfigureAwait(false);

            var newVideoCount = result.NewVideos.Count;
            logChecked(result, null);

            var message = result.Success
                ? (newVideoCount > 0
                    ? $"Found {newVideoCount} new video(s) - click Download All to queue"
                    : $"No new videos found ({result.ExistingVideosSkipped} downloaded, {result.TotalEntriesFound} total)")
                : $"Failed: {result.ErrorMessage}";

            await _onUi(() =>
            {
                // Found videos stay on the operation so the user can download them on the channel's route
                if (newVideoCount > 0)
                {
                    operation.VpnRoute = vpnRoute;
                    operation.AddFoundVideos(result.NewVideos);
                }

                operation.Description = message;
            }).ConfigureAwait(false);

            if (newVideoCount > 0)
            {
                _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.NewVideosFound, foundData(newVideoCount));
                RaiseNewVideosFound(name, newVideoCount);
            }

            _history.Complete(operation, result.Success ? OperationStatus.Completed : OperationStatus.Failed,
                result.Success ? null : result.ErrorMessage);
            terminal.Finish(result.Success);
            return new ChannelCheckRun(operation, result);
        }
        catch (Exception ex)
        {
            var failed = new ChannelCheckResult { Success = false, ErrorMessage = ex.Message };
            logChecked(failed, ex);
            var error = $"[ERROR] {ex.GetType().Name}: {ex.Message}";
            terminal.Write(error);
            await _onUi(() =>
            {
                operation.AppendOutput(error);
                operation.Description = $"Failed: {ex.Message}";
            }).ConfigureAwait(false);
            _history.Complete(operation, OperationStatus.Failed, ex.Message);
            terminal.Finish(false);
            return new ChannelCheckRun(operation, failed);
        }
    }

    /// <summary>A check found new videos: the channel's or playlist's name and how many. Once per check.</summary>
    public static event Action<string, int>? NewVideosFound;

    /// <summary>Tells whoever listens (the OS notifications) that a check found new videos.</summary>
    public static void RaiseNewVideosFound(string name, int count)
    {
        try
        {
            NewVideosFound?.Invoke(name, count);
        }
        catch (Exception ex)
        {
            LoggerService.ForContext<ChannelCheckRunner>().LogError(ex, "A new-videos handler failed for {Name}", name);
        }
    }

    private void LogChecked(string checkedEvent, ChannelCheckResult result, Exception? error, object data)
    {
        if (error != null)
            _logger.LogError(error, "Event: {Event}, Data: {@Data}", checkedEvent, data);
        else if (result.Success)
            _logger.LogInformation("Event: {Event}, Data: {@Data}", checkedEvent, data);
        else
            _logger.LogWarning("Event: {Event}, Data: {@Data}", checkedEvent, data);
    }

    private ICheckTerminal OpenPooledTerminal(string title)
    {
#pragma warning disable CS0618 // The pool reuses the oldest finished terminal, as the Subscriptions screen always did
        var terminal = TerminalService.Instance.CreateTerminal(title);
#pragma warning restore CS0618
        _logger.LogInformation("Event: {Event}, Data: {@Data}", LogEvents.TerminalCreated, new { TerminalId = terminal.Id, Title = terminal.Title });
        return new PooledTerminal(terminal);
    }

    private sealed class PooledTerminal(TerminalInstance terminal) : ICheckTerminal
    {
        public void Write(string line) => terminal.AppendLine(line);

        public void Finish(bool success) => TerminalService.Instance.ReleaseTerminal(terminal, success);
    }
}
