using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Serilog;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// The app's log and the clipboard, for every place that shows what happened: open the log folder, copy the
/// latest log, or copy a result.
/// </summary>
public static class AppLog
{
    /// <summary>How many of the newest log lines "Copy log" copies.</summary>
    public const int CopiedLines = 2000;

    /// <summary>The folder the app writes its log files to.</summary>
    public static string Folder => Path.Combine(AppPaths.LocalRoot, "Make-It-Offline", "logs");

    /// <summary>The newest log file, or null when there is none.</summary>
    public static string? LatestFile()
    {
        try
        {
            return Directory.Exists(Folder)
                ? new DirectoryInfo(Folder).GetFiles("makeitoffline-*.log")
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Select(f => f.FullName)
                    .FirstOrDefault()
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The last lines of the newest log file, read while the app keeps writing to it. Null when there is no log.
    /// </summary>
    public static string? ReadLatest(int lines = CopiedLines)
    {
        var file = LatestFile();
        if (file == null)
            return null;
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var kept = new Queue<string>(lines);
            while (reader.ReadLine() is { } line)
            {
                if (kept.Count == lines)
                    kept.Dequeue();
                kept.Enqueue(line);
            }

            return $"Log: {file}{Environment.NewLine}{string.Join(Environment.NewLine, kept)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning("Could not read the log {File}: {Error}", file, ex.Message);
            return null;
        }
    }

    /// <summary>Opens the log folder in the file manager. False when it does not exist or cannot be opened.</summary>
    public static bool OpenFolder()
    {
        try
        {
            if (!Directory.Exists(Folder))
            {
                Log.Warning("Log folder not found: {Folder}", Folder);
                return false;
            }

            SystemShell.Start(new System.Diagnostics.ProcessStartInfo { FileName = Folder, UseShellExecute = true });
            Log.Information("Opened log folder: {Folder}", Folder);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not open the log folder {Folder}", Folder);
            return false;
        }
    }

    /// <summary>Puts text on the clipboard. False when there is no clipboard to put it on.</summary>
    public static async Task<bool> CopyAsync(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        try
        {
            var window = (global::Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            var clipboard = window == null ? null : TopLevel.GetTopLevel(window)?.Clipboard;
            if (clipboard == null)
                return false;
            await clipboard.SetTextAsync(text);
            Log.Information("Copied {Length} characters to the clipboard", text.Length);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning("Could not copy to the clipboard: {Error}", ex.Message);
            return false;
        }
    }

    /// <summary>Copies the newest lines of the log. False when there is no log or no clipboard.</summary>
    public static async Task<bool> CopyLatestAsync() => await CopyAsync(ReadLatest());
}
