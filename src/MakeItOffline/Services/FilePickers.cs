using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Serilog;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Shows the system file dialogs. The command line can answer a dialog in advance, because it cannot control system windows.
/// </summary>
public static class FilePickers
{
    private static readonly Queue<string> PreparedAnswers = new();

    /// <summary>
    /// Use this path for the next file dialog instead of showing it.
    /// </summary>
    public static void PrepareAnswer(string path) => PreparedAnswers.Enqueue(path);

    public static void ClearAnswers() => PreparedAnswers.Clear();

    public static async Task<string?> PickFolderAsync(TopLevel owner, FolderPickerOpenOptions options)
    {
        if (PreparedAnswers.TryDequeue(out var prepared))
        {
            return prepared;
        }

        var folders = await owner.StorageProvider.OpenFolderPickerAsync(options);
        return GetPath(folders.FirstOrDefault());
    }

    public static async Task<string?> PickFileAsync(TopLevel owner, FilePickerOpenOptions options)
    {
        if (PreparedAnswers.TryDequeue(out var prepared))
        {
            return prepared;
        }

        var files = await owner.StorageProvider.OpenFilePickerAsync(options);
        return GetPath(files.FirstOrDefault());
    }

    public static async Task<string?> PickSaveFileAsync(TopLevel owner, FilePickerSaveOptions options)
    {
        if (PreparedAnswers.TryDequeue(out var prepared))
        {
            return prepared;
        }

        return GetPath(await owner.StorageProvider.SaveFilePickerAsync(options));
    }

    private static string? GetPath(IStorageItem? item)
    {
        if (item == null)
        {
            Log.Debug("File dialog cancelled");
            return null;
        }

        // Network locations have no local path, but their address may still be usable
        var path = item.TryGetLocalPath();
        if (string.IsNullOrEmpty(path) && item.Path.IsAbsoluteUri)
        {
            path = item.Path.LocalPath;
        }

        Log.Information("File dialog picked {Uri} -> {Path}", item.Path, path ?? "(none)");
        return string.IsNullOrEmpty(path) ? null : path;
    }
}
