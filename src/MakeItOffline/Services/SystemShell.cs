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
}
