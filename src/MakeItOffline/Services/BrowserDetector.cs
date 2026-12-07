using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace MakeItOffline.Avalonia.Services;

/// <summary>A browser profile yt-dlp can read cookies from. <see cref="Id"/> is what goes after "browser:".</summary>
public sealed record BrowserProfileInfo(string Id, string Name);

/// <summary>A browser found on this computer, with its profiles (empty when the browser has no profiles, like Opera).</summary>
public sealed record DetectedBrowser(string Id, string Name, IReadOnlyList<BrowserProfileInfo> Profiles)
{
    /// <summary>Chrome and the browsers built on it, which on Windows encrypt their cookies for the browser only.</summary>
    public bool IsChromiumBased => BrowserDetector.ChromiumBased.Contains(Id);
}

/// <summary>Finds the browsers yt-dlp can read cookies from that are installed on this computer.</summary>
public interface IBrowserDetector
{
    IReadOnlyList<DetectedBrowser> Detect();
}

/// <summary>The folders browsers keep their data in, for one user.</summary>
public sealed record BrowserLocations(BrowserPlatform Platform, string Home, string LocalAppData, string RoamingAppData, string ConfigHome)
{
    /// <summary>
    /// Test only: when set to a folder, browsers are looked for as if it were the user's home folder (with
    /// AppData\Local, AppData\Roaming, .config and Library inside it), so tests do not depend on what the
    /// test machine has installed.
    /// </summary>
    public const string HomeOverrideVariable = "MAKEITOFFLINE_TEST_BROWSER_HOME";

    public static BrowserPlatform CurrentPlatform =>
        OperatingSystem.IsWindows() ? BrowserPlatform.Windows
        : OperatingSystem.IsMacOS() ? BrowserPlatform.MacOS
        : BrowserPlatform.Linux;

    public static BrowserLocations FromEnvironment()
    {
        var overrideHome = Environment.GetEnvironmentVariable(HomeOverrideVariable);
        if (!string.IsNullOrWhiteSpace(overrideHome))
            return UnderHome(CurrentPlatform, overrideHome);

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        return new BrowserLocations(
            CurrentPlatform,
            home,
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            string.IsNullOrWhiteSpace(config) ? Path.Combine(home, ".config") : config);
    }

    /// <summary>Every folder inside <paramref name="home"/>, laid out the way each system lays them out.</summary>
    public static BrowserLocations UnderHome(BrowserPlatform platform, string home) => new(
        platform,
        home,
        Path.Combine(home, "AppData", "Local"),
        Path.Combine(home, "AppData", "Roaming"),
        Path.Combine(home, ".config"));
}

public enum BrowserPlatform
{
    Windows,
    MacOS,
    Linux
}

/// <summary>
/// Looks in the folders where each browser yt-dlp supports keeps its data, the same folders yt-dlp reads, and lists
/// the profiles in them. Only reads the browsers' profile lists, never their cookies.
/// </summary>
public sealed class BrowserDetector : IBrowserDetector
{
    internal static readonly HashSet<string> ChromiumBased = ["brave", "chrome", "chromium", "edge", "opera", "vivaldi", "whale"];

    /// <summary>Every browser yt-dlp reads cookies from, with the name Settings shows.</summary>
    public static IReadOnlyList<(string Id, string Name)> Supported { get; } =
    [
        ("brave", "Brave"),
        ("chrome", "Google Chrome"),
        ("chromium", "Chromium"),
        ("edge", "Microsoft Edge"),
        ("firefox", "Firefox"),
        ("opera", "Opera"),
        ("safari", "Safari"),
        ("vivaldi", "Vivaldi"),
        ("whale", "Naver Whale")
    ];

    private readonly BrowserLocations _locations;
    private readonly ILoggerService _logger;

    public BrowserDetector(BrowserLocations? locations = null, ILoggerService? logger = null)
    {
        _locations = locations ?? BrowserLocations.FromEnvironment();
        _logger = logger ?? LoggerService.ForContext<BrowserDetector>();
    }

    public static string NameOf(string id) =>
        Supported.FirstOrDefault(b => string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase)).Name ?? id;

    public IReadOnlyList<DetectedBrowser> Detect()
    {
        var watch = Stopwatch.StartNew();
        var found = new List<DetectedBrowser>();
        foreach (var (id, name) in Supported)
        {
            try
            {
                var browser = id switch
                {
                    "firefox" => DetectFirefox(),
                    "safari" => DetectSafari(),
                    _ => DetectChromium(id, name)
                };
                if (browser != null)
                    found.Add(browser);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                // One unreadable browser folder must not hide the others
                _logger.LogWarning("Could not look for {Browser}: {ErrorType}: {Message}", id, ex.GetType().Name, ex.Message);
            }
        }

        _logger.LogInformation("Browsers found in {Ms} ms: {Browsers}", watch.ElapsedMilliseconds,
            found.Count == 0 ? "none" : string.Join(", ", found.Select(b => $"{b.Id} ({b.Profiles.Count} profiles)")));
        return found;
    }

    // ===== Chrome and the browsers built on it =====

    /// <summary>The user data folder of a Chromium browser, the same one yt-dlp reads.</summary>
    internal string? ChromiumUserDataDir(string id)
    {
        var l = _locations;
        return l.Platform switch
        {
            BrowserPlatform.Windows => id switch
            {
                "brave" => Path.Combine(l.LocalAppData, "BraveSoftware", "Brave-Browser", "User Data"),
                "chrome" => Path.Combine(l.LocalAppData, "Google", "Chrome", "User Data"),
                "chromium" => Path.Combine(l.LocalAppData, "Chromium", "User Data"),
                "edge" => Path.Combine(l.LocalAppData, "Microsoft", "Edge", "User Data"),
                "opera" => Path.Combine(l.RoamingAppData, "Opera Software", "Opera Stable"),
                "vivaldi" => Path.Combine(l.LocalAppData, "Vivaldi", "User Data"),
                "whale" => Path.Combine(l.LocalAppData, "Naver", "Naver Whale", "User Data"),
                _ => null
            },
            BrowserPlatform.MacOS => Path.Combine(l.Home, "Library", "Application Support") is var support
                ? id switch
                {
                    "brave" => Path.Combine(support, "BraveSoftware", "Brave-Browser"),
                    "chrome" => Path.Combine(support, "Google", "Chrome"),
                    "chromium" => Path.Combine(support, "Chromium"),
                    "edge" => Path.Combine(support, "Microsoft Edge"),
                    "opera" => Path.Combine(support, "com.operasoftware.Opera"),
                    "vivaldi" => Path.Combine(support, "Vivaldi"),
                    "whale" => Path.Combine(support, "Naver", "Whale"),
                    _ => null
                }
                : null,
            _ => id switch
            {
                "brave" => Path.Combine(l.ConfigHome, "BraveSoftware", "Brave-Browser"),
                "chrome" => Path.Combine(l.ConfigHome, "google-chrome"),
                "chromium" => Path.Combine(l.ConfigHome, "chromium"),
                "edge" => Path.Combine(l.ConfigHome, "microsoft-edge"),
                "opera" => Path.Combine(l.ConfigHome, "opera"),
                "vivaldi" => Path.Combine(l.ConfigHome, "vivaldi"),
                "whale" => Path.Combine(l.ConfigHome, "naver-whale"),
                _ => null
            }
        };
    }

    private DetectedBrowser? DetectChromium(string id, string name)
    {
        var dir = ChromiumUserDataDir(id);
        if (dir == null || !Directory.Exists(dir))
            return null;

        // Opera keeps one profile right in its folder
        if (id == "opera")
            return HasChromiumCookies(dir) ? new DetectedBrowser(id, name, []) : null;

        var profiles = ChromiumProfilesFromLocalState(dir);
        if (profiles.Count == 0)
        {
            profiles = Directory.EnumerateDirectories(dir)
                .Select(Path.GetFileName)
                .Where(folder => folder == "Default" || folder!.StartsWith("Profile ", StringComparison.Ordinal))
                .Select(folder => new BrowserProfileInfo(folder!, folder!))
                .ToList();
        }

        profiles = profiles.Where(p => Directory.Exists(Path.Combine(dir, p.Id))).OrderBy(p => p.Id == "Default" ? 0 : 1)
            .ThenBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToList();
        return profiles.Count == 0 ? null : new DetectedBrowser(id, name, profiles);
    }

    /// <summary>"Local State" names each profile folder ("Profile 1") with the name the browser shows ("Work").</summary>
    private static List<BrowserProfileInfo> ChromiumProfilesFromLocalState(string dir)
    {
        var localState = Path.Combine(dir, "Local State");
        if (!File.Exists(localState))
            return [];

        using var stream = File.OpenRead(localState);
        using var json = JsonDocument.Parse(stream);
        if (!json.RootElement.TryGetProperty("profile", out var profile) ||
            !profile.TryGetProperty("info_cache", out var cache) ||
            cache.ValueKind != JsonValueKind.Object)
            return [];

        return cache.EnumerateObject()
            .Select(p => new BrowserProfileInfo(p.Name,
                p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("name", out var shown) &&
                shown.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(shown.GetString())
                    ? shown.GetString()!
                    : p.Name))
            .ToList();
    }

    private static bool HasChromiumCookies(string profileDir) =>
        File.Exists(Path.Combine(profileDir, "Network", "Cookies")) || File.Exists(Path.Combine(profileDir, "Cookies"));

    // ===== Firefox =====

    /// <summary>The folders that can hold Firefox's profiles.ini: the usual one, and on Linux the Snap and Flatpak ones.</summary>
    internal IEnumerable<string> FirefoxRoots()
    {
        var l = _locations;
        switch (l.Platform)
        {
            case BrowserPlatform.Windows:
                yield return Path.Combine(l.RoamingAppData, "Mozilla", "Firefox");
                break;
            case BrowserPlatform.MacOS:
                yield return Path.Combine(l.Home, "Library", "Application Support", "Firefox");
                break;
            default:
                yield return Path.Combine(l.Home, ".mozilla", "firefox");
                yield return Path.Combine(l.Home, "snap", "firefox", "common", ".mozilla", "firefox");
                yield return Path.Combine(l.Home, ".var", "app", "org.mozilla.firefox", ".mozilla", "firefox");
                break;
        }
    }

    private DetectedBrowser? DetectFirefox()
    {
        var profiles = new List<BrowserProfileInfo>();
        foreach (var root in FirefoxRoots())
        {
            var ini = Path.Combine(root, "profiles.ini");
            if (File.Exists(ini))
                profiles.AddRange(FirefoxProfiles(root, File.ReadAllLines(ini)));
        }

        // Two profiles can have the same name (one in Snap and one in the usual place): tell them apart
        var duplicated = profiles.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        profiles = profiles.Select(p => duplicated.Contains(p.Name) ? p with { Name = $"{p.Name} ({Path.GetFileName(p.Id)})" } : p).ToList();
        return profiles.Count == 0 ? null : new DetectedBrowser("firefox", "Firefox", profiles);
    }

    /// <summary>
    /// The profiles in profiles.ini whose folder exists, the one Firefox opens first leading. Each profile's id is its
    /// full folder path, which yt-dlp accepts wherever Firefox is installed (Snap and Flatpak too).
    /// </summary>
    internal static IEnumerable<BrowserProfileInfo> FirefoxProfiles(string root, IEnumerable<string> iniLines)
    {
        var sections = new List<Dictionary<string, string>>();
        Dictionary<string, string>? current = null;
        foreach (var raw in iniLines)
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["[section]"] = line[1..^1] };
                sections.Add(current);
            }
            else if (current != null && line.IndexOf('=') is var eq and > 0)
            {
                current[line[..eq].Trim()] = line[(eq + 1)..].Trim();
            }
        }

        // Newer Firefox records the profile it opens in an [Install…] section; older ones mark it Default=1
        var installDefault = sections.Where(s => s["[section]"].StartsWith("Install", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.GetValueOrDefault("Default")).FirstOrDefault(d => !string.IsNullOrEmpty(d));

        var found = new List<(BrowserProfileInfo Profile, bool IsDefault)>();
        foreach (var section in sections.Where(s => s["[section]"].StartsWith("Profile", StringComparison.OrdinalIgnoreCase)))
        {
            if (!section.TryGetValue("Path", out var path) || string.IsNullOrWhiteSpace(path))
                continue;
            var relative = section.GetValueOrDefault("IsRelative", "1") != "0";
            var full = relative ? Path.GetFullPath(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar))) : path;
            if (!Directory.Exists(full))
                continue;
            var name = section.GetValueOrDefault("Name");
            var isDefault = installDefault != null ? string.Equals(installDefault, path, StringComparison.Ordinal) : section.GetValueOrDefault("Default") == "1";
            found.Add((new BrowserProfileInfo(full, string.IsNullOrWhiteSpace(name) ? Path.GetFileName(full) : name), isDefault));
        }

        return found.OrderByDescending(f => f.IsDefault).Select(f => f.Profile);
    }

    // ===== Safari =====

    private DetectedBrowser? DetectSafari()
    {
        if (_locations.Platform != BrowserPlatform.MacOS)
            return null;
        var home = _locations.Home;
        var found = File.Exists(Path.Combine(home, "Library", "Containers", "com.apple.Safari", "Data", "Library", "Cookies", "Cookies.binarycookies")) ||
                    File.Exists(Path.Combine(home, "Library", "Cookies", "Cookies.binarycookies"));
        return found ? new DetectedBrowser("safari", "Safari", []) : null;
    }
}
