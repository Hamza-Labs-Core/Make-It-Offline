using System;
using System.Diagnostics;
using Serilog;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Opens files, folders and links in other programs.
/// </summary>
public static class SystemShell
{
    /// <summary>
    /// When set to 1, nothing is opened in other programs. For tests in a visible window.
    /// </summary>
    public const string SuppressVariable = "MAKEITOFFLINE_NO_EXTERNAL";

    /// <summary>
    /// Set when there is no desktop to open things on. The request is then only remembered.
    /// </summary>
    public static bool IsSuppressed { get; set; } = Environment.GetEnvironmentVariable(SuppressVariable) == "1";

    /// <summary>
    /// What was last asked to be opened.
    /// </summary>
    public static string? LastOpened { get; private set; }

    public static void Start(string fileName, string arguments = "")
    {
        Start(new ProcessStartInfo { FileName = fileName, Arguments = arguments });
    }

    public static void Start(ProcessStartInfo startInfo)
    {
        var arguments = startInfo.ArgumentList.Count > 0 ? string.Join(' ', startInfo.ArgumentList) : startInfo.Arguments;
        LastOpened = $"{startInfo.FileName} {arguments}".Trim();

        if (IsSuppressed)
        {
            Log.Information("Not opened in another program: {Target}", LastOpened);
            return;
        }

        Process.Start(startInfo);
    }

    /// <summary>
    /// Reveals <paramref name="filePath"/> selected in the OS file manager when it exists on disk,
    /// falling back to opening <paramref name="fallbackFolder"/>.
    /// </summary>
    public static void RevealFile(string? filePath, string? fallbackFolder = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath) && System.IO.File.Exists(filePath))
        {
            if (OperatingSystem.IsWindows())
            {
                Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{filePath}\"",
                    UseShellExecute = true
                });
                return;
            }

            if (OperatingSystem.IsMacOS())
            {
                var psi = new ProcessStartInfo { FileName = "open", UseShellExecute = false };
                psi.ArgumentList.Add("-R");
                psi.ArgumentList.Add(filePath);
                Start(psi);
                return;
            }
        }

        var folder = fallbackFolder ?? (string.IsNullOrWhiteSpace(filePath) ? null : System.IO.Path.GetDirectoryName(filePath));
        if (!string.IsNullOrWhiteSpace(folder))
        {
            Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
        }
    }
}
