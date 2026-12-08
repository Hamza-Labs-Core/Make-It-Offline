using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// The folders a scan for files already on disk looks through: where a channel's or playlist's videos are saved, and
/// where they were saved before. The scanner skips the ones that are not there and reads nested ones once.
/// </summary>
public static class ScanFolders
{
    /// <summary>
    /// A channel's folders: its own download folder, the folders its downloaded videos are in, and the folder named
    /// after it in the app's download folder and in the library folder (where its next download would go).
    /// </summary>
    public static IReadOnlyList<string> ForChannel(Channel channel, IEnumerable<string> videoFiles, string appFolder, string? libraryRoot)
    {
        var folders = new List<string?> { channel.DownloadFolder };
        folders.AddRange(videoFiles.Select(Path.GetDirectoryName));
        folders.Add(LibraryFolderRepair.ChannelFolderInLibrary(appFolder, channel.Name));
        if (!string.IsNullOrWhiteSpace(libraryRoot))
            folders.Add(LibraryFolderRepair.ChannelFolderInLibrary(libraryRoot, channel.Name));
        return Clean(folders);
    }

    /// <summary>A playlist's folders: its own, its channel's, and the folders its downloaded videos are in.</summary>
    public static IReadOnlyList<string> ForPlaylist(Playlist playlist, Channel? channel, IEnumerable<string> videoFiles, string appFolder, string? libraryRoot)
    {
        var folders = new List<string?> { playlist.DownloadFolder };
        folders.AddRange(videoFiles.Select(Path.GetDirectoryName));
        if (channel != null)
            folders.AddRange(ForChannel(channel, [], appFolder, libraryRoot));
        else
            folders.Add(LibraryFolderRepair.ChannelFolderInLibrary(appFolder, playlist.Name));
        return Clean(folders);
    }

    /// <summary>
    /// Every folder of the library: each channel's and playlist's own folder, the app's download folder, and
    /// Tartube's data folder when there is one.
    /// </summary>
    public static IReadOnlyList<string> ForAll(IEnumerable<string?> subscriptionFolders, string appFolder, string? tartubeFolder) =>
        Clean(subscriptionFolders.Append(appFolder).Append(tartubeFolder));

    private static IReadOnlyList<string> Clean(IEnumerable<string?> folders) =>
        folders
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => Path.TrimEndingDirectorySeparator(f!.Trim()))
            .Distinct(System.StringComparer.OrdinalIgnoreCase)
            .ToList();
}
