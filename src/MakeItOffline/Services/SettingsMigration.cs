using System.Collections.Generic;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Brings settings saved by an older version up to date when they are loaded.
/// </summary>
public static class SettingsMigration
{
    /// <summary>
    /// Changes old values in place and says what was changed, for the log.
    /// </summary>
    public static IReadOnlyList<string> Apply(AppSettings settings)
    {
        var changes = new List<string>();

        // Before the Settings overhaul "every language" could be chosen twice: as Download.WriteSubtitles (every creator-made
        // language, live chat left out) and as Subtitle.DownloadAllLanguages under "Auto-download subtitles"
        // (every language including live chat and machine translations). Settings now has one choice, and
        // "every language" means the first.
        if (settings.Subtitle is { AutoDownload: true, DownloadAllLanguages: true })
        {
            settings.Subtitle.AutoDownload = false;
            settings.Subtitle.DownloadAllLanguages = false;
            settings.Download ??= new DownloadSettings();
            settings.Download.WriteSubtitles = true;
            changes.Add("Subtitles: \"all languages\" now saves every creator-made language");
        }

        return changes;
    }
}
