using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Logging;
using MakeItOffline.Avalonia.Models;

namespace MakeItOffline.Avalonia.Services;

public sealed class VpnGatewayManager : IVpnGatewayManager
{
    private const int FirstPort = 18120;
    private const int MaxConfigBytes = 1024 * 1024;
    private const string ReleasesApiUrl = "https://api.github.com/repos/windtf/wireproxy/releases/latest";

    private readonly AppSettings _settings;
    private readonly SettingsService _settingsService;
    private readonly ILoggerService _logger;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly string _configDirectory;
    private readonly string _toolsDirectory;
    private readonly string? _wireProxyPathOverride;
    private readonly bool _searchSystemPath;
    private readonly Func<ProcessStartInfo, Process?> _processStarter;
    private readonly Dictionary<string, RunningGateway> _running = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SemaphoreSlim> _routeLocks = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _knownManagedRouteNames;
    private readonly SemaphoreSlim _importGate = new(1, 1);
    private readonly SemaphoreSlim _installGate = new(1, 1);
    private bool _disposed;

    public event EventHandler? RoutesChanged;

    public VpnGatewayManager(AppSettings settings, SettingsService settingsService, ILoggerService logger)
        : this(settings, settingsService, logger, null, null, null, null)
    {
    }

    internal VpnGatewayManager(
        AppSettings settings,
        SettingsService settingsService,
        ILoggerService logger,
        HttpClient? httpClient = null,
        string? storageRoot = null,
        string? wireProxyPath = null,
        Func<ProcessStartInfo, Process?>? processStarter = null,
        bool searchSystemPath = true)
    {
        _settings = settings;
        _settingsService = settingsService;
        _logger = logger;
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _ownsHttpClient = httpClient == null;
        if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Make-It-Offline");

        var root = storageRoot ?? Path.Combine(AppPaths.LocalRoot, "Make-It-Offline", "vpn");
        _configDirectory = Path.Combine(root, "configs");
        _toolsDirectory = Path.Combine(root, "tools");
        Directory.CreateDirectory(_configDirectory);
        Directory.CreateDirectory(_toolsDirectory);
        _wireProxyPathOverride = wireProxyPath;
        _searchSystemPath = searchSystemPath;
        _processStarter = processStarter ?? Process.Start;
        _settings.ManagedVpnRoutes ??= new List<ManagedVpnRoute>();
        _knownManagedRouteNames = new HashSet<string>(
            _settings.ManagedVpnRoutes.Select(route => route.Name),
            StringComparer.OrdinalIgnoreCase);
    }

    public bool IsWireProxyAvailable => FindWireProxyExecutable() != null;

    public string? FindWireProxyExecutable()
    {
        var executableName = OperatingSystem.IsWindows() ? "wireproxy.exe" : "wireproxy";
        if (!string.IsNullOrWhiteSpace(_wireProxyPathOverride) && File.Exists(_wireProxyPathOverride))
            return _wireProxyPathOverride;

        var local = Path.Combine(_toolsDirectory, executableName);
        if (File.Exists(local))
            return local;
        if (!_searchSystemPath)
            return null;

        foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator,
                     StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(folder, executableName);
                if (File.Exists(candidate))
                    return candidate;
            }
            catch (ArgumentException)
            {
            }
        }

        return null;
    }

    public IReadOnlyList<ManagedVpnRoute> GetRoutes() => _settings.ManagedVpnRoutes;

    public async Task<VpnBulkImportResult> ImportWireGuardConfigsFromFolderAsync(
        string sourceFolder,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(sourceFolder))
        {
            return new VpnBulkImportResult(0, 0, 1, [$"Folder not found: {sourceFolder}"]);
        }

        var files = Directory.EnumerateFiles(sourceFolder, "*.conf", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (files.Count == 0)
        {
            return new VpnBulkImportResult(0, 0, 1, ["No .conf files were found in the selected folder."]);
        }

        return await ImportWireGuardConfigsAsync(files, cancellationToken);
    }

    public async Task<VpnImportResult> ImportWireGuardConfigAsync(string sourceFilePath, string? customName = null)
    {
        var before = _settings.ManagedVpnRoutes.Select(route => route.ConfigFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = await ImportCoreAsync([sourceFilePath], customName, CancellationToken.None);
        var route = _settings.ManagedVpnRoutes.FirstOrDefault(item => !before.Contains(item.ConfigFileName));
        return result.Imported == 1 && route != null
            ? new VpnImportResult(true, route, null)
            : new VpnImportResult(false, null, result.Errors.FirstOrDefault() ?? result.Message);
    }

    public Task<VpnBulkImportResult> ImportWireGuardConfigsAsync(
        IEnumerable<string> sourceFilePaths,
        CancellationToken cancellationToken = default) =>
        ImportCoreAsync(sourceFilePaths, null, cancellationToken);

    private async Task<VpnBulkImportResult> ImportCoreAsync(
        IEnumerable<string> sourceFilePaths,
        string? customName,
        CancellationToken cancellationToken)
    {
        await _importGate.WaitAsync(cancellationToken);
        try
        {
            var errors = new List<string>();
            var candidates = new List<ImportCandidate>();
            var existingHashes = await GetExistingConfigHashesAsync(cancellationToken);
            var skipped = 0;
            var failed = 0;

            foreach (var sourcePath in sourceFilePaths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var fileName = Path.GetFileName(sourcePath);
                try
                {
                    if (!sourcePath.EndsWith(".conf", StringComparison.OrdinalIgnoreCase) || !File.Exists(sourcePath))
                        throw new InvalidDataException("Not an existing WireGuard .conf file.");
                    var info = new FileInfo(sourcePath);
                    if (info.Length <= 0 || info.Length > MaxConfigBytes)
                        throw new InvalidDataException("The file is empty or too large.");

                    var bytes = await File.ReadAllBytesAsync(sourcePath, cancellationToken);
                    ValidateWireGuardConfig(bytes);
                    var hash = Convert.ToHexString(SHA256.HashData(bytes));
                    if (!existingHashes.Add(hash))
                    {
                        skipped++;
                        continue;
                    }

                    candidates.Add(new ImportCandidate(sourcePath, bytes, hash));
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or DecoderFallbackException)
                {
                    failed++;
                    errors.Add($"{fileName}: {ex.Message}");
                }
            }

            if (candidates.Count > 0 && !IsWireProxyAvailable)
            {
                var install = await InstallWireProxyAsync(null, cancellationToken);
                if (!install.Success)
                {
                    errors.Add(install.Message);
                    return new VpnBulkImportResult(0, skipped, failed + candidates.Count, errors);
                }
            }

            var importedRoutes = new List<ManagedVpnRoute>();
            foreach (var candidate in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var preferredName = candidates.Count == 1 && !string.IsNullOrWhiteSpace(customName)
                        ? customName
                        : Path.GetFileNameWithoutExtension(candidate.SourcePath);
                    var route = await ImportCandidateAsync(candidate, preferredName, cancellationToken);
                    importedRoutes.Add(route);
                    _settings.ManagedVpnRoutes.Add(route);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    failed++;
                    errors.Add($"{Path.GetFileName(candidate.SourcePath)}: {ex.Message}");
                }
            }

            if (importedRoutes.Count > 0)
            {
                try
                {
                    SyncVpnGateways();
                    await _settingsService.SaveSettingsAsync(_settings);
                }
                catch
                {
                    foreach (var route in importedRoutes)
                    {
                        _settings.ManagedVpnRoutes.Remove(route);
                        DeleteRouteFiles(route);
                    }
                    SyncVpnGateways();
                    throw;
                }
            }

            if (importedRoutes.Count > 0)
            {
                _logger.LogInformation("Event: {Event}, Imported={Imported}, Skipped={Skipped}, Failed={Failed}",
                    LogEvents.VpnConfigImported, importedRoutes.Count, skipped, failed);
                RoutesChanged?.Invoke(this, EventArgs.Empty);
            }

            return new VpnBulkImportResult(importedRoutes.Count, skipped, failed, errors);
        }
        finally
        {
            _importGate.Release();
        }
    }

    private async Task<ManagedVpnRoute> ImportCandidateAsync(
        ImportCandidate candidate,
        string preferredName,
        CancellationToken cancellationToken)
    {
        var name = UniqueRouteName(preferredName);
        var port = NextFreePort();
        var configFileName = $"{Guid.NewGuid():N}.conf";
        var configPath = Path.Combine(_configDirectory, configFileName);
        var temporaryPath = configPath + ".tmp";
        await File.WriteAllBytesAsync(temporaryPath, candidate.Bytes, cancellationToken);
        File.Move(temporaryPath, configPath);

        var route = new ManagedVpnRoute
        {
            Name = name,
            ConfigFileName = configFileName,
            Port = port,
            StatusMessage = "Stopped"
        };

        try
        {
            await WriteProxyConfigAsync(route, cancellationToken);
            return route;
        }
        catch
        {
            File.Delete(configPath);
            throw;
        }
    }

    private async Task<HashSet<string>> GetExistingConfigHashesAsync(CancellationToken cancellationToken)
    {
        var hashes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var route in _settings.ManagedVpnRoutes)
        {
            var path = Path.Combine(_configDirectory, route.ConfigFileName);
            if (!File.Exists(path))
                continue;
            var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
            hashes.Add(Convert.ToHexString(SHA256.HashData(bytes)));
        }
        return hashes;
    }

    private static void ValidateWireGuardConfig(byte[] bytes)
    {
        var text = new UTF8Encoding(false, true).GetString(bytes);
        var section = string.Empty;
        var privateKey = false;
        var publicKey = false;
        var endpoint = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
                continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                continue;
            }

            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || pair[1].Length == 0)
                continue;
            privateKey |= section.Equals("Interface", StringComparison.OrdinalIgnoreCase) &&
                          pair[0].Equals("PrivateKey", StringComparison.OrdinalIgnoreCase);
            publicKey |= section.Equals("Peer", StringComparison.OrdinalIgnoreCase) &&
                         pair[0].Equals("PublicKey", StringComparison.OrdinalIgnoreCase);
            endpoint |= section.Equals("Peer", StringComparison.OrdinalIgnoreCase) &&
                        pair[0].Equals("Endpoint", StringComparison.OrdinalIgnoreCase);
        }

        if (!privateKey || !publicKey || !endpoint)
            throw new InvalidDataException("Missing Interface.PrivateKey, Peer.PublicKey, or Peer.Endpoint.");
    }

    private string UniqueRouteName(string? preferredName)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(['=', '\r', '\n']).ToHashSet();
        var baseName = new string((preferredName ?? "Proton server").Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim();
        if (baseName.Length == 0)
            baseName = "Proton server";
        if (baseName.Length > 80)
            baseName = baseName[..80].Trim();

        var name = baseName;
        var suffix = 2;
        while (_settings.ManagedVpnRoutes.Any(route => route.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ||
               name.Equals(VpnRoutes.Default, StringComparison.OrdinalIgnoreCase) ||
               name.Equals(VpnRoutes.Direct, StringComparison.OrdinalIgnoreCase))
        {
            name = $"{baseName} {suffix++}";
        }
        return name;
    }

    private int NextFreePort()
    {
        var used = _settings.ManagedVpnRoutes.Select(route => route.Port).ToHashSet();
        for (var port = FirstPort; port < FirstPort + 1000; port++)
        {
            if (used.Contains(port))
                continue;
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                listener.Stop();
                return port;
            }
            catch (SocketException)
            {
            }
        }
        throw new IOException("No free loopback port is available for the VPN gateway.");
    }

    private async Task WriteProxyConfigAsync(ManagedVpnRoute route, CancellationToken cancellationToken)
    {
        var configPath = Path.Combine(_configDirectory, route.ConfigFileName);
        var content = $"WGConfig = {configPath}{Environment.NewLine}[Socks5]{Environment.NewLine}BindAddress = 127.0.0.1:{route.Port}{Environment.NewLine}";
        await File.WriteAllTextAsync(GetProxyConfigPath(route), content, new UTF8Encoding(false), cancellationToken);
    }

    private string GetProxyConfigPath(ManagedVpnRoute route) =>
        Path.Combine(_configDirectory, route.ConfigFileName + ".proxy");

    private void SyncVpnGateways()
    {
        var managedNames = _settings.ManagedVpnRoutes.Select(route => route.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        managedNames.UnionWith(_knownManagedRouteNames);
        var external = (_settings.VpnGateways ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line =>
            {
                var name = line.Split('=', 2)[0].Trim();
                return !managedNames.Contains(name);
            });
        var managed = _settings.ManagedVpnRoutes.Select(route => $"{route.Name}={route.Endpoint}");
        _settings.VpnGateways = string.Join('\n', external.Concat(managed));
        _knownManagedRouteNames.Clear();
        _knownManagedRouteNames.UnionWith(_settings.ManagedVpnRoutes.Select(route => route.Name));
    }

    public async Task<bool> RemoveRouteAsync(string routeName)
    {
        var route = _settings.ManagedVpnRoutes.FirstOrDefault(item => item.Name.Equals(routeName, StringComparison.OrdinalIgnoreCase));
        if (route == null)
            return false;

        StopRoute(routeName);
        _settings.ManagedVpnRoutes.Remove(route);
        DeleteRouteFiles(route);
        SyncVpnGateways();
        await _settingsService.SaveSettingsAsync(_settings);
        _logger.LogInformation("Event: {Event}, Route={Route}", LogEvents.VpnRouteRemoved, routeName);
        RoutesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void DeleteRouteFiles(ManagedVpnRoute route)
    {
        try
        {
            File.Delete(Path.Combine(_configDirectory, route.ConfigFileName));
            File.Delete(GetProxyConfigPath(route));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    public async Task<(bool Success, string? ErrorMessage)> EnsureRouteRunningAsync(
        string? routeName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(routeName) || VpnRoutes.IsDirect(routeName))
            return (true, null);
        var route = _settings.ManagedVpnRoutes.FirstOrDefault(item => item.Name.Equals(routeName, StringComparison.OrdinalIgnoreCase));
        if (route == null)
            return (true, null);

        SemaphoreSlim? routeLock;
        lock (_running)
        {
            if (!_routeLocks.TryGetValue(route.Name, out routeLock))
            {
                routeLock = new SemaphoreSlim(1, 1);
                _routeLocks[route.Name] = routeLock;
            }
        }

        await routeLock!.WaitAsync(cancellationToken);
        try
        {
            lock (_running)
            {
                if (_running.TryGetValue(route.Name, out var existing) && !existing.Process.HasExited)
                    return (true, null);
                if (existing != null)
                {
                    _running.Remove(route.Name);
                    existing.Dispose();
                }
            }

            route.IsBusy = true;
            route.StatusMessage = "Starting...";
            RoutesChanged?.Invoke(this, EventArgs.Empty);

            if (!File.Exists(Path.Combine(_configDirectory, route.ConfigFileName)) || !File.Exists(GetProxyConfigPath(route)))
                return FailRoute(route, "The imported VPN configuration is missing.");
            if (!IsWireProxyAvailable)
            {
                var install = await InstallWireProxyAsync(null, cancellationToken);
                if (!install.Success)
                    return FailRoute(route, install.Message);
            }

            var executable = FindWireProxyExecutable();
            if (executable == null)
                return FailRoute(route, "WireProxy is not installed.");

            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = _configDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add("--config");
            startInfo.ArgumentList.Add(GetProxyConfigPath(route));

            var process = _processStarter(startInfo);
            if (process == null)
                return FailRoute(route, "WireProxy could not be started.");
            var running = new RunningGateway(process);
            process.OutputDataReceived += (_, args) => running.Append(args.Data);
            process.ErrorDataReceived += (_, args) => running.Append(args.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            lock (_running)
                _running[route.Name] = running;

            for (var attempt = 0; attempt < 80; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (process.HasExited)
                {
                    var output = running.GetOutput();
                    if (output.Contains("key", StringComparison.OrdinalIgnoreCase))
                        output = "WireProxy rejected the imported configuration.";
                    StopRoute(route.Name);
                    return FailRoute(route, string.IsNullOrWhiteSpace(output) ? "WireProxy exited during startup." : output);
                }
                if (await IsPortListeningAsync(route.Port, cancellationToken))
                {
                    route.IsRunning = true;
                    route.IsBusy = false;
                    route.StatusMessage = "Running";
                    _logger.LogInformation("Event: {Event}, Route={Route}, Port={Port}",
                        LogEvents.VpnGatewayStarted, route.Name, route.Port);
                    RoutesChanged?.Invoke(this, EventArgs.Empty);
                    return (true, null);
                }
                await Task.Delay(100, cancellationToken);
            }

            StopRoute(route.Name);
            return FailRoute(route, "The VPN gateway did not open its local port in time.");
        }
        catch (OperationCanceledException)
        {
            StopRoute(route.Name);
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            StopRoute(route.Name);
            return FailRoute(route, ex.Message);
        }
        finally
        {
            route.IsBusy = false;
            routeLock.Release();
        }
    }

    private (bool Success, string? ErrorMessage) FailRoute(ManagedVpnRoute route, string message)
    {
        route.IsRunning = false;
        route.IsBusy = false;
        route.StatusMessage = message;
        _logger.LogWarning("Event: {Event}, Route={Route}, Error={Error}", LogEvents.VpnGatewayFailed, route.Name, message);
        RoutesChanged?.Invoke(this, EventArgs.Empty);
        return (false, message);
    }

    private static async Task<bool> IsPortListeningAsync(int port, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, port, cancellationToken);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    public void StopRoute(string routeName)
    {
        RunningGateway? running = null;
        lock (_running)
        {
            if (_running.TryGetValue(routeName, out running))
                _running.Remove(routeName);
        }

        if (running != null)
        {
            try
            {
                if (!running.Process.HasExited)
                {
                    running.Process.Kill(entireProcessTree: true);
                    running.Process.WaitForExit(2000);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
            }
            finally
            {
                running.Dispose();
            }
        }

        var route = _settings.ManagedVpnRoutes.FirstOrDefault(item => item.Name.Equals(routeName, StringComparison.OrdinalIgnoreCase));
        if (route != null)
        {
            route.IsRunning = false;
            route.IsBusy = false;
            route.StatusMessage = "Stopped";
            route.LastExitIp = null;
        }
        if (running != null)
        {
            _logger.LogInformation("Event: {Event}, Route={Route}", LogEvents.VpnGatewayStopped, routeName);
            RoutesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void StopAll()
    {
        foreach (var name in _settings.ManagedVpnRoutes.Select(route => route.Name).ToList())
            StopRoute(name);
    }

    public async Task<VpnTestResult> TestRouteAsync(string routeName, CancellationToken cancellationToken = default)
    {
        var route = _settings.ManagedVpnRoutes.FirstOrDefault(item => item.Name.Equals(routeName, StringComparison.OrdinalIgnoreCase));
        if (route == null)
            return new VpnTestResult(false, null, "The managed VPN route does not exist.");
        var started = await EnsureRouteRunningAsync(routeName, cancellationToken);
        if (!started.Success)
            return new VpnTestResult(false, null, started.ErrorMessage ?? "The VPN gateway could not start.");

        try
        {
            using var handler = new HttpClientHandler
            {
                Proxy = new WebProxy(new Uri(route.Endpoint)),
                UseProxy = true
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
            var exitIp = (await client.GetStringAsync("https://api.ipify.org", cancellationToken)).Trim();
            route.LastExitIp = exitIp;
            return new VpnTestResult(true, exitIp, $"Connected through {exitIp}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            return new VpnTestResult(false, null, ex.Message);
        }
    }

    public async Task<(bool Success, string Message)> InstallWireProxyAsync(
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (IsWireProxyAvailable)
            return (true, "WireProxy is already installed.");

        await _installGate.WaitAsync(cancellationToken);
        string? archivePath = null;
        string? temporaryBinary = null;
        try
        {
            if (IsWireProxyAvailable)
                return (true, "WireProxy is already installed.");
            progress?.Report("Finding the latest WireProxy release...");
            using var releaseResponse = await _httpClient.GetAsync(ReleasesApiUrl, cancellationToken);
            releaseResponse.EnsureSuccessStatusCode();
            using var document = JsonDocument.Parse(await releaseResponse.Content.ReadAsStringAsync(cancellationToken));
            var assetName = GetPlatformAssetName();
            var assets = document.RootElement.GetProperty("assets").EnumerateArray();
            JsonElement asset = default;
            var found = false;
            foreach (var item in assets)
            {
                if (item.GetProperty("name").GetString() == assetName)
                {
                    asset = item;
                    found = true;
                    break;
                }
            }
            if (!found)
                return (false, $"The WireProxy release does not include {assetName}.");
            var url = asset.GetProperty("browser_download_url").GetString();
            var digest = asset.TryGetProperty("digest", out var digestProperty) ? digestProperty.GetString() : null;
            if (!IsTrustedAssetUrl(url) || string.IsNullOrWhiteSpace(digest) || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                return (false, "The WireProxy release did not provide a trusted SHA-256 digest.");

            progress?.Report("Downloading WireProxy...");
            archivePath = Path.Combine(_toolsDirectory, Guid.NewGuid().ToString("N") + ".tar.gz");
            await using (var source = await _httpClient.GetStreamAsync(url, cancellationToken))
            await using (var destination = File.Create(archivePath))
                await source.CopyToAsync(destination, cancellationToken);
            await using (var hashStream = File.OpenRead(archivePath))
            {
                var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, cancellationToken)).ToLowerInvariant();
                if (!actualHash.Equals(digest[7..], StringComparison.OrdinalIgnoreCase))
                    return (false, "WireProxy download checksum verification failed.");
            }

            progress?.Report("Installing WireProxy...");
            var executableName = OperatingSystem.IsWindows() ? "wireproxy.exe" : "wireproxy";
            temporaryBinary = Path.Combine(_toolsDirectory, Guid.NewGuid().ToString("N") + ".tmp");
            await using (var archive = File.OpenRead(archivePath))
            await using (var gzip = new GZipStream(archive, CompressionMode.Decompress))
            {
                var reader = new TarReader(gzip);
                TarEntry? entry;
                var extracted = false;
                while ((entry = await reader.GetNextEntryAsync(cancellationToken: cancellationToken)) != null)
                {
                    if (entry.EntryType != TarEntryType.RegularFile ||
                        !Path.GetFileName(entry.Name).Equals(executableName, StringComparison.OrdinalIgnoreCase) || entry.DataStream == null)
                        continue;
                    await using var output = File.Create(temporaryBinary);
                    await entry.DataStream.CopyToAsync(output, cancellationToken);
                    extracted = true;
                    break;
                }
                if (!extracted)
                    return (false, "The WireProxy archive did not contain the expected executable.");
            }

            var target = Path.Combine(_toolsDirectory, executableName);
            File.Move(temporaryBinary, target, true);
            temporaryBinary = null;
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(target, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                    UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
            _logger.LogInformation("Event: {Event}, Asset={Asset}", LogEvents.WireProxyInstalled, assetName);
            return (true, "WireProxy installed successfully.");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or InvalidOperationException or UnauthorizedAccessException)
        {
            return (false, $"WireProxy installation failed: {ex.Message}");
        }
        finally
        {
            if (archivePath != null)
                TryDelete(archivePath);
            if (temporaryBinary != null)
                TryDelete(temporaryBinary);
            _installGate.Release();
        }
    }

    internal static string GetPlatformAssetName()
    {
        var platform = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "darwin" : "linux";
        var architecture = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "amd64",
            Architecture.X86 => "386",
            Architecture.Arm64 => "arm64",
            Architecture.Arm => "arm",
            _ => throw new InvalidOperationException("This processor architecture is not supported by WireProxy releases.")
        };
        return $"wireproxy_{platform}_{architecture}.tar.gz";
    }

    private static bool IsTrustedAssetUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.Host == "github.com" &&
        (uri.AbsolutePath.StartsWith("/windtf/wireproxy/releases/download/", StringComparison.OrdinalIgnoreCase) ||
         uri.AbsolutePath.StartsWith("/octeep/wireproxy/releases/download/", StringComparison.OrdinalIgnoreCase));

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        StopAll();
        if (_ownsHttpClient)
            _httpClient.Dispose();
        _importGate.Dispose();
        _installGate.Dispose();
    }

    private sealed record ImportCandidate(string SourcePath, byte[] Bytes, string Hash);

    private sealed class RunningGateway : IDisposable
    {
        private readonly StringBuilder _output = new();
        public Process Process { get; }
        public RunningGateway(Process process) => Process = process;
        public void Append(string? line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return;
            lock (_output)
            {
                if (_output.Length > 8192)
                    _output.Remove(0, _output.Length - 4096);
                _output.AppendLine(line);
            }
        }
        public string GetOutput()
        {
            lock (_output)
                return _output.ToString().Trim();
        }
        public void Dispose() => Process.Dispose();
    }
}
