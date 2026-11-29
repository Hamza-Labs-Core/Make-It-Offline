using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Microsoft.Win32;

namespace MakeItOffline.Avalonia.Services.Proton;

internal sealed class ProtonBrowserSession : IProtonApiTransport, IAsyncDisposable
{
    private const string AccountUrl = "https://account.protonvpn.com/downloads";
    private readonly Process _process;
    private readonly CdpClient _client;
    private string? _uid;

    private ProtonBrowserSession(Process process, CdpClient client)
    {
        _process = process;
        _client = client;
    }

    public static async Task<ProtonBrowserSession> LaunchAsync(CancellationToken cancellationToken)
    {
        var executable = FindBrowserExecutable() ?? throw new InvalidOperationException(
            "Opera, Microsoft Edge, Chrome, or Chromium is required for automatic Proton setup. You can still use folder import.");
        var profile = Path.Combine(AppPaths.LocalRoot, "Make-It-Offline", "proton-browser");
        Directory.CreateDirectory(profile);
        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = false
        };
        foreach (var argument in new[]
        {
            "--remote-debugging-address=127.0.0.1",
            "--remote-debugging-port=0",
            "--no-first-run",
            "--no-default-browser-check",
            $"--user-data-dir={profile}",
            AccountUrl
        })
        {
            startInfo.ArgumentList.Add(argument);
        }

        var process = Process.Start(startInfo) ?? throw new InvalidOperationException("The browser could not be started.");
        try
        {
            var port = await WaitForDebuggerPortAsync(process, profile, cancellationToken);
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var pagesJson = await http.GetStringAsync($"http://127.0.0.1:{port}/json/list", cancellationToken);
            using var pages = JsonDocument.Parse(pagesJson);
            var socketUrl = pages.RootElement.EnumerateArray()
                .Where(page => page.TryGetProperty("type", out var type) && type.GetString() == "page")
                .Select(page => page.TryGetProperty("webSocketDebuggerUrl", out var url) ? url.GetString() : null)
                .FirstOrDefault(url => !string.IsNullOrWhiteSpace(url));
            if (socketUrl == null)
                throw new InvalidOperationException("No browser page was available for Proton sign-in.");
            var client = await CdpClient.ConnectAsync(socketUrl, cancellationToken);
            var session = new ProtonBrowserSession(process, client);
            using var navigation = await client.CallAsync("Page.navigate", new { url = AccountUrl }, cancellationToken);
            return session;
        }
        catch
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
            }
            process.Dispose();
            throw;
        }
    }

    public async Task WaitForAuthenticationAsync(IProgress<string>? progress, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(10));
        while (true)
        {
            timeout.Token.ThrowIfCancellationRequested();
            if (_process.HasExited)
                throw new OperationCanceledException("The Proton sign-in browser was closed.", timeout.Token);
            try
            {
                var address = await _client.EvaluateAsync("location.href", timeout.Token);
                if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Host == "account.protonvpn.com")
                {
                    var status = await FetchStatusAsync("vpn/v2", timeout.Token);
                    if (status == 200)
                        return;
                    progress?.Report("Sign in to Proton in the opened browser, including 2FA if requested...");
                }
                else
                {
                    progress?.Report("Sign in to Proton in the opened browser, including 2FA if requested...");
                }
            }
            catch (InvalidOperationException ex)
            {
                progress?.Report($"Waiting for Proton sign-in: {ex.Message}");
            }
            await Task.Delay(TimeSpan.FromSeconds(2), timeout.Token);
        }
    }

    public Task<string> GetAsync(string path, CancellationToken cancellationToken) => FetchJsonAsync(path, null, cancellationToken);

    public Task<string> PostAsync(string path, object body, CancellationToken cancellationToken) =>
        FetchJsonAsync(path, JsonSerializer.Serialize(body), cancellationToken);

    private async Task<string> FetchJsonAsync(string path, string? body, CancellationToken cancellationToken)
    {
        var response = await FetchAsync(path, body, cancellationToken);
        if (response.Status == 401 || response.Status == 403)
            throw new ProtonAuthenticationRequiredException();
        if (response.Status < 200 || response.Status >= 300)
            throw new InvalidOperationException($"Proton API returned HTTP {response.Status}: {ReadApiError(response.Body)}");
        return response.Body;
    }

    private async Task<int> FetchStatusAsync(string path, CancellationToken cancellationToken)
    {
        var response = await FetchAsync(path, null, cancellationToken);
        return response.Status;
    }

    private async Task<ProtonApiResponse> FetchAsync(string path, string? body, CancellationToken cancellationToken)
    {
        var uid = await GetUidAsync(cancellationToken);
        var method = body == null ? "GET" : "POST";
        var script = $$"""
            (async () => {
                const headers = { 'Accept': 'application/vnd.protonmail.v1+json' };
                const uid = {{JsonSerializer.Serialize(uid)}};
                if (uid) headers['x-pm-uid'] = uid;
                const appVersion = document.querySelector('meta[name="app-version"]')?.content ||
                    document.querySelector('meta[name="application-version"]')?.content ||
                    document.documentElement.getAttribute('data-app-version') || '';
                if (appVersion) headers['x-pm-appversion'] = appVersion;
                const body = {{JsonSerializer.Serialize(body)}};
                if (body !== null) headers['Content-Type'] = 'application/json';
                const response = await fetch({{JsonSerializer.Serialize("/api/" + path)}}, {
                    method: {{JsonSerializer.Serialize(method)}},
                    credentials: 'include',
                    headers,
                    body
                });
                const text = await response.text();
                return JSON.stringify({ status: response.status, body: text });
            })()
            """;
        var result = await _client.EvaluateAsync(script, cancellationToken) ?? throw new InvalidOperationException("The Proton page returned no response.");
        using var document = JsonDocument.Parse(result);
        return new ProtonApiResponse(
            document.RootElement.GetProperty("status").GetInt32(),
            document.RootElement.GetProperty("body").GetString() ?? string.Empty);
    }

    private async Task<string?> GetUidAsync(CancellationToken cancellationToken)
    {
        if (_uid != null)
            return _uid;
        using var response = await _client.CallAsync("Storage.getAllCookies", null, cancellationToken);
        var cookies = response.RootElement.GetProperty("result").GetProperty("cookies").EnumerateArray();
        foreach (var cookie in cookies)
        {
            var name = cookie.GetProperty("name").GetString();
            if (name?.Equals("x-pm-uid", StringComparison.OrdinalIgnoreCase) == true)
                _uid = cookie.GetProperty("value").GetString();
            if (_uid == null && name?.StartsWith("AUTH-", StringComparison.OrdinalIgnoreCase) == true)
                _uid = name[5..];
        }
        return _uid;
    }

    private static string ReadApiError(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.TryGetProperty("Error", out var error) ? error.GetString() ?? "Request failed" : "Request failed";
        }
        catch (JsonException)
        {
            return "Request failed";
        }
    }

    private static async Task<int> WaitForDebuggerPortAsync(Process process, string profile, CancellationToken cancellationToken)
    {
        var file = Path.Combine(profile, "DevToolsActivePort");
        for (var attempt = 0; attempt < 150; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (process.HasExited)
                throw new InvalidOperationException("The browser exited before Proton sign-in opened.");
            if (File.Exists(file))
            {
                try
                {
                    var firstLine = (await File.ReadAllLinesAsync(file, cancellationToken)).FirstOrDefault();
                    if (int.TryParse(firstLine, out var port) && port > 0)
                        return port;
                }
                catch (IOException)
                {
                }
            }
            await Task.Delay(100, cancellationToken);
        }
        throw new InvalidOperationException("The browser did not enable its local automation connection.");
    }

    internal static string? FindBrowserExecutable()
    {
        var defaultBrowser = FindWindowsDefaultBrowser();
        if (defaultBrowser != null)
        {
            if (!IsSupportedBrowser(defaultBrowser))
            {
                throw new InvalidOperationException(
                    $"Your default browser ({Path.GetFileName(defaultBrowser)}) does not support the required Chromium automation. Use a Chromium-based default browser or folder import.");
            }
            return defaultBrowser;
        }

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programsX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string[] candidates = OperatingSystem.IsWindows()
            ? [
                Path.Combine(local, "Programs", "Opera", "opera.exe"),
                Path.Combine(local, "Programs", "Opera GX", "opera.exe"),
                Path.Combine(programs, "Opera", "opera.exe"),
                Path.Combine(programsX86, "Opera", "opera.exe"),
                Path.Combine(programsX86, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(programs, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(programs, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(programsX86, "Google", "Chrome", "Application", "chrome.exe")
            ]
            : OperatingSystem.IsMacOS()
                ? [
                    "/Applications/Opera.app/Contents/MacOS/Opera",
                    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
                    "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
                    "/Applications/Chromium.app/Contents/MacOS/Chromium"
                ]
                : ["/usr/bin/opera", "/usr/bin/chromium", "/usr/bin/chromium-browser", "/usr/bin/google-chrome"];
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
                return candidate;
        }

        string[] pathNames = OperatingSystem.IsWindows()
            ? ["opera.exe", "msedge.exe", "chrome.exe"]
            : ["opera", "chromium", "chromium-browser", "google-chrome"];
        foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator,
                     StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var name in pathNames)
            {
                try
                {
                    var candidate = Path.Combine(folder, name);
                    if (File.Exists(candidate))
                        return candidate;
                }
                catch (ArgumentException)
                {
                }
            }
        }
        return null;
    }

    private static string? FindWindowsDefaultBrowser()
    {
        if (!OperatingSystem.IsWindows())
            return null;
        try
        {
            using var association = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice");
            var programId = association?.GetValue("ProgId") as string;
            if (string.IsNullOrWhiteSpace(programId))
                return null;
            using var commandKey = Registry.ClassesRoot.OpenSubKey($@"{programId}\shell\open\command");
            var command = commandKey?.GetValue(null) as string;
            var executable = TryExtractExecutable(command);
            return executable != null && File.Exists(executable) ? executable : null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return null;
        }
    }

    internal static string? TryExtractExecutable(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return null;
        command = Environment.ExpandEnvironmentVariables(command.Trim());
        if (command.StartsWith('"'))
        {
            var end = command.IndexOf('"', 1);
            return end > 1 ? command[1..end] : null;
        }
        var extension = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return extension >= 0 ? command[..(extension + 4)].Trim() : command.Split(' ', 2)[0];
    }

    internal static bool IsSupportedBrowser(string path) =>
        Path.GetFileNameWithoutExtension(path).ToLowerInvariant() is
            "opera" or "msedge" or "chrome" or "chromium" or "brave" or "vivaldi" or "arc";

    public async ValueTask DisposeAsync()
    {
        try
        {
            using var response = await _client.CallAsync("Browser.close", null, CancellationToken.None);
        }
        catch
        {
        }
        await _client.DisposeAsync();
        try
        {
            if (!_process.HasExited)
            {
                if (!_process.WaitForExit(2000))
                    _process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
        }
        _process.Dispose();
    }

    private sealed record ProtonApiResponse(int Status, string Body);
}

internal sealed class ProtonAuthenticationRequiredException : Exception
{
    public ProtonAuthenticationRequiredException() : base("Proton sign-in is required.")
    {
    }
}
