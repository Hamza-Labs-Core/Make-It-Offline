using System.Collections.Generic;
using System.Linq;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Which kinds of downloads may start: recordings have their own limit, so a long stream never takes a download's
/// slot and downloads never keep a stream from being recorded.
/// </summary>
public static class DownloadSlots
{
    /// <summary>Whether a download, and whether a recording, may start beside the running ones.</summary>
    public static (bool Download, bool Recording) Count(IEnumerable<DownloadItem> running, int maxDownloads, int maxRecordings)
    {
        var items = running.ToList();
        var recordings = items.Count(i => i.IsLiveRecording);
        var downloads = items.Count - recordings;
        return (downloads < maxDownloads, recordings < maxRecordings);
    }
}
