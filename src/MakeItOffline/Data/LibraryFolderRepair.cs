using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Microsoft.EntityFrameworkCore;

namespace MakeItOffline.Avalonia.Data;

/// <summary>
/// Gives channels and playlists without a download folder the folder their existing videos live in.
/// Libraries imported from Tartube before folders were stored keep every channel's videos in one folder
/// (for example O:\Youtube\ChannelName); new downloads belong there too, not in the app's default folder.
/// Runs at startup and only fills empty values; a folder that is already set is never changed.
/// </summary>
public sealed class LibraryFolderRepair
{
    private readonly IDbContextFactory<MakeItOfflineDbContext> _contextFactory;
    private readonly ILoggerService _logger;

    public LibraryFolderRepair(IDbContextFactory<MakeItOfflineDbContext> contextFactory, ILoggerService logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    /// <param name="appDownloadFolder">
    /// The app's own download folder. Files the app put there itself (into the wrong place) are ignored,
    /// so they never become a channel's folder.
    /// </param>
    /// <param name="fallbackLibraryFolder">
    /// The library folder to look in when no channel has a folder to tell where the library is (Tartube's data folder).
    /// </param>
    /// <returns>How many channels and playlists received a folder.</returns>
    public async Task<(int Channels, int Playlists)> FillMissingFoldersAsync(
        string? appDownloadFolder,
        string? fallbackLibraryFolder = null,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var channels = await context.Channels
            .Where(c => c.DownloadFolder == null || c.DownloadFolder == "")
            .ToListAsync(cancellationToken);
        var channelCount = 0;
        if (channels.Count > 0)
        {
            var ids = channels.Select(c => c.Id).ToList();
            var paths = await context.Videos
                .Where(v => v.ChannelId != null && ids.Contains(v.ChannelId.Value) && v.FilePath != null)
                .Select(v => new { ChannelId = v.ChannelId!.Value, v.FilePath })
                .ToListAsync(cancellationToken);
            var byChannel = paths.ToLookup(p => p.ChannelId, p => p.FilePath!);
            foreach (var channel in channels)
            {
                var folder = PickFolder(byChannel[channel.Id], appDownloadFolder);
                if (folder == null)
                    continue;
                channel.DownloadFolder = folder;
                channelCount++;
                _logger.LogInformation("Channel {Channel} now downloads to its existing folder {Folder}", channel.Name, folder);
            }
        }

        // Tartube keeps every channel and playlist in a folder named after it, directly inside its downloads
        // folder. That folder is the common parent of the channel folders found above. A playlist's videos sit
        // in their channels' folders, so for playlists (and channels without videos) the name decides.
        // Folders already saved, plus the ones just found (not saved yet, so not visible to a query).
        // Folders inside the app's own download folder say nothing about where the library is.
        var savedFolders = await context.Channels.AsNoTracking()
            .Where(c => c.DownloadFolder != null && c.DownloadFolder != "")
            .Select(c => c.DownloadFolder!)
            .ToListAsync(cancellationToken);
        var libraryRoot = PickLibraryRoot(savedFolders
                .Concat(channels.Where(c => !string.IsNullOrWhiteSpace(c.DownloadFolder)).Select(c => c.DownloadFolder!))
                .Where(folder => !IsInside(folder, appDownloadFolder)))
            ?? fallbackLibraryFolder;
        var playlistCount = 0;
        if (libraryRoot != null)
        {
            foreach (var channel in channels.Where(c => string.IsNullOrWhiteSpace(c.DownloadFolder)))
            {
                var folder = FolderByName(libraryRoot, channel.Name);
                if (folder == null)
                    continue;
                channel.DownloadFolder = folder;
                channelCount++;
                _logger.LogInformation("Channel {Channel} now downloads to its existing folder {Folder}", channel.Name, folder);
            }

            // A channel given a folder inside the app's own download folder (where downloads landed by mistake)
            // goes back to its library folder when it has one
            if (!string.IsNullOrWhiteSpace(appDownloadFolder))
            {
                var misplaced = (await context.Channels
                        .Where(c => c.DownloadFolder != null && c.DownloadFolder != "")
                        .ToListAsync(cancellationToken))
                    .Where(c => IsInside(c.DownloadFolder!, appDownloadFolder));
                foreach (var channel in misplaced)
                {
                    var folder = FolderByName(libraryRoot, channel.Name);
                    if (folder == null)
                        continue;
                    _logger.LogInformation("Channel {Channel} moves from {OldFolder} back to its library folder {Folder}",
                        channel.Name, channel.DownloadFolder!, folder);
                    channel.DownloadFolder = folder;
                    channelCount++;
                }
            }

            var playlists = await context.Playlists
                .Where(p => p.DownloadFolder == null || p.DownloadFolder == "")
                .ToListAsync(cancellationToken);
            foreach (var playlist in playlists)
            {
                var folder = FolderByName(libraryRoot, playlist.Name);
                if (folder == null)
                    continue;
                playlist.DownloadFolder = folder;
                playlistCount++;
                _logger.LogInformation("Playlist {Playlist} now downloads to its existing folder {Folder}", playlist.Name, folder);
            }
        }

        if (channelCount + playlistCount > 0)
            await context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Library folder repair: {Channels} channels and {Playlists} playlists received a folder",
            channelCount, playlistCount);
        return (channelCount, playlistCount);
    }

    /// <summary>Whether a folder is the app's own download folder or inside it.</summary>
    internal static bool IsInside(string folder, string? appDownloadFolder)
    {
        if (string.IsNullOrWhiteSpace(appDownloadFolder))
            return false;
        var appRoot = Path.TrimEndingDirectorySeparator(appDownloadFolder) + Path.DirectorySeparatorChar;
        return (Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar)
            .StartsWith(appRoot, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The folder most channel folders sit in (Tartube's downloads folder), or null when there are none.
    /// </summary>
    internal static string? PickLibraryRoot(IEnumerable<string> channelFolders) =>
        channelFolders
            .Select(folder => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder)))
            .Where(parent => !string.IsNullOrWhiteSpace(parent))
            .GroupBy(parent => parent!, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault();

    /// <summary>
    /// The existing folder named after a channel or playlist inside the library folder, or null.
    /// </summary>
    internal static string? FolderByName(string libraryRoot, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return null;
        var folder = Path.Combine(libraryRoot, name);
        return Directory.Exists(folder) ? folder : null;
    }

    /// <summary>
    /// The folder a channel without one gets inside the library folder: an existing folder named after it,
    /// or a new one with its name made safe for the file system.
    /// </summary>
    internal static string ChannelFolderInLibrary(string libraryRoot, string name) =>
        FolderByName(libraryRoot, name) ?? Path.Combine(libraryRoot, DownloadService.SanitizeFolderName(name));

    /// <summary>
    /// The folder holding most of the given files, ignoring files inside the app's own download folder.
    /// </summary>
    internal static string? PickFolder(IEnumerable<string> filePaths, string? appDownloadFolder)
    {
        var appRoot = string.IsNullOrWhiteSpace(appDownloadFolder)
            ? null
            : Path.TrimEndingDirectorySeparator(appDownloadFolder) + Path.DirectorySeparatorChar;
        return filePaths
            .Select(path =>
            {
                try
                {
                    return Path.GetDirectoryName(path);
                }
                catch (ArgumentException)
                {
                    return null;
                }
            })
            .Where(folder => !string.IsNullOrWhiteSpace(folder))
            .Where(folder => appRoot == null ||
                             !(folder + Path.DirectorySeparatorChar).StartsWith(appRoot, StringComparison.OrdinalIgnoreCase))
            .GroupBy(folder => folder!, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.Key)
            .FirstOrDefault();
    }
}
