using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace MakeItOffline.Avalonia.Services.Import;

/// <summary>
/// Finds the Tartube installation's data folder (where tartube.db and every channel's folder live) from
/// Tartube's own settings.json, so the app can use the same library without the user pointing at it.
/// </summary>
public static class TartubeLocator
{
    /// <summary>
    /// Tartube's data folder from the most recently saved Tartube settings file, or null when Tartube is
    /// not installed or its data folder is not available (for example a disconnected drive).
    /// </summary>
    public static string? FindDataDirectory() => FindDataDirectory(SettingsFileCandidates());

    internal static string? FindDataDirectory(IEnumerable<string> settingsFiles) =>
        settingsFiles
            .Where(File.Exists)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Select(ReadDataDirectory)
            .FirstOrDefault(folder => folder != null && Directory.Exists(folder));

    /// <summary>
    /// Where Tartube keeps settings.json: on Windows inside its bundled MSYS2 home folder, on Linux and
    /// macOS in the user's configuration folder.
    /// </summary>
    internal static IEnumerable<string> SettingsFileCandidates()
    {
        // Under a test data root, only a Tartube placed inside it is found, never the machine's real one
        var dataRoot = Environment.GetEnvironmentVariable(AppPaths.DataRootVariable);
        var isolated = !string.IsNullOrWhiteSpace(dataRoot);
        var localAppData = isolated ? AppPaths.LocalRoot : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var home = isolated ? dataRoot! : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var candidates = new List<string>();

        var msysHome = Path.Combine(localAppData, "Tartube", "msys64", "home");
        try
        {
            if (Directory.Exists(msysHome))
            {
                candidates.AddRange(Directory.EnumerateDirectories(msysHome)
                    .Select(user => Path.Combine(user, "tartube", "settings.json")));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An unreadable folder only means Tartube's settings cannot be found there
        }

        candidates.Add(Path.Combine(home, ".config", "tartube", "settings.json"));
        candidates.Add(Path.Combine(home, "Library", "Application Support", "tartube", "settings.json"));
        return candidates;
    }

    /// <summary>The "data_dir" value of a Tartube settings file, or null when it has none or cannot be read.</summary>
    internal static string? ReadDataDirectory(string settingsFile)
    {
        try
        {
            using var stream = File.OpenRead(settingsFile);
            using var document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("data_dir", out var dataDir) &&
                   dataDir.ValueKind == JsonValueKind.String &&
                   !string.IsNullOrWhiteSpace(dataDir.GetString())
                ? dataDir.GetString()
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
