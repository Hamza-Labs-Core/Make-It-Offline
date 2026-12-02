using System;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using Serilog;

namespace MakeItOffline.Avalonia.Services.DesktopNotifications;

/// <summary>
/// The notifier for this computer. With external programs suppressed (tests, headless runs) nothing is shown; the
/// gate still records what would have been (<see cref="DesktopNotificationGate.LastNotified"/>).
/// </summary>
public static class DesktopNotifiers
{
    public static IDesktopNotifier? CreateDefault()
    {
        if (SystemShell.IsSuppressed)
            return null;
        if (OperatingSystem.IsWindows())
            return new WindowsToastNotifier();
        if (OperatingSystem.IsMacOS())
            return new MacNotifier();
        if (OperatingSystem.IsLinux())
            return new LinuxNotifier();
        return null;
    }

    /// <summary>Runs a program with input on its standard input, off the UI thread; returns its output.</summary>
    internal static async Task<(int Code, string Output, string Error)> RunAsync(string program, string? input, TimeSpan timeout, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(program)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        if (input != null)
            startInfo.StandardInputEncoding = new UTF8Encoding(false);
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"{program} could not be started");
        if (input != null)
            await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var cancel = new System.Threading.CancellationTokenSource(timeout);
        try
        {
            await process.WaitForExitAsync(cancel.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            return (-1, string.Empty, "timed out");
        }

        return (process.ExitCode, await output, await error);
    }

    internal static void Run(string name, Func<Task> show)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await show();
            }
            catch (Exception ex)
            {
                Log.Warning("The {Notifier} notification could not be shown: {ErrorType}: {Message}", name, ex.GetType().Name, ex.Message);
            }
        });
    }
}

/// <summary>
/// Windows: a toast through the Windows Runtime notification API, run by Windows PowerShell (no extra package and no
/// Windows-only build). The script comes on standard input, so the text is never on a command line. A click is seen
/// while the script waits (25 seconds); a click later from the Action Center only opens the notification.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsToastNotifier : IDesktopNotifier
{
    public string Name => "windows-toast";

    public void Show(DesktopNotification notification, Action onClick) => DesktopNotifiers.Run(Name, async () =>
    {
        var (code, output, error) = await DesktopNotifiers.RunAsync("powershell.exe", BuildScript(notification.Title, notification.Body),
            TimeSpan.FromSeconds(40), "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-Command", "-");
        if (code != 0)
            Log.Warning("Windows toast failed: {Error}", error.Trim());
        else if (output.Contains("activated", StringComparison.Ordinal))
            onClick();
    });

    /// <summary>The PowerShell that shows the toast. Text is XML-escaped inside a single-quoted string.</summary>
    internal static string BuildScript(string title, string body)
    {
        static string Text(string value) => (SecurityElement.Escape(value) ?? string.Empty).Replace("'", "''", StringComparison.Ordinal);
        var xml = $"<toast><visual><binding template=\"ToastGeneric\"><text>{Text(title)}</text><text>{Text(body)}</text></binding></visual></toast>";
        return string.Join("\n",
            "$ErrorActionPreference = 'Stop'",
            "[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null",
            "[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] | Out-Null",
            "$xml = New-Object Windows.Data.Xml.Dom.XmlDocument",
            $"$xml.LoadXml('{xml}')",
            "$toast = New-Object Windows.UI.Notifications.ToastNotification $xml",
            "$appId = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe'",
            "$notifier = [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId)",
            "Register-ObjectEvent -InputObject $toast -EventName Activated -SourceIdentifier MioActivated | Out-Null",
            "$notifier.Show($toast)",
            "if (Wait-Event -SourceIdentifier MioActivated -Timeout 25) { 'activated' }",
            "");
    }
}

/// <summary>macOS: Notification Center through AppleScript's "display notification", the script on standard input.</summary>
[SupportedOSPlatform("macos")]
public sealed class MacNotifier : IDesktopNotifier
{
    public string Name => "osascript";

    public void Show(DesktopNotification notification, Action onClick) => DesktopNotifiers.Run(Name, async () =>
    {
        var (code, _, error) = await DesktopNotifiers.RunAsync("osascript", BuildScript(notification.Title, notification.Body), TimeSpan.FromSeconds(15), "-");
        if (code != 0)
            Log.Warning("macOS notification failed: {Error}", error.Trim());
    });

    internal static string BuildScript(string title, string body)
    {
        static string Quote(string value) => "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
        return $"display notification {Quote(body)} with title {Quote(title)}\n";
    }
}

/// <summary>
/// Linux: org.freedesktop.Notifications through libnotify's notify-send, with a "Show" action where it is supported
/// (libnotify 0.7.9 and later), which tells the app about a click.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxNotifier : IDesktopNotifier
{
    public string Name => "notify-send";

    public void Show(DesktopNotification notification, Action onClick) => DesktopNotifiers.Run(Name, async () =>
    {
        var (code, output, error) = await DesktopNotifiers.RunAsync("notify-send", null, TimeSpan.FromMinutes(2),
            "--app-name=Make-It-Offline", "--action=default=Show", "--wait", notification.Title, notification.Body);
        if (code == 0 && output.Contains("default", StringComparison.Ordinal))
        {
            onClick();
            return;
        }

        if (code != 0)
        {
            // An older notify-send without actions
            (code, _, error) = await DesktopNotifiers.RunAsync("notify-send", null, TimeSpan.FromSeconds(15),
                "--app-name=Make-It-Offline", notification.Title, notification.Body);
            if (code != 0)
                Log.Warning("Linux notification failed: {Error}", error.Trim());
        }
    });
}
