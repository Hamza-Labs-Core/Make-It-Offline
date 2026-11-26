using System;
using System.Collections.Generic;
using System.Linq;
using YoutubeDLSharp.Options;

namespace MakeItOffline.Avalonia.Services;

internal static class VpnRoutes
{
    public const string Default = "App default";

    public static List<string> Choices(string? configuration) =>
        [Default, .. Read(configuration).Select(route => route.Name).Distinct(StringComparer.OrdinalIgnoreCase)];

    public static string? Selection(string? choice) => choice == Default ? null : choice;

    public static string DescribeError(string? route, string error)
    {
        if (route != null &&
            (error.Contains("SOCKS", StringComparison.OrdinalIgnoreCase) ||
             error.Contains("ProxyError", StringComparison.OrdinalIgnoreCase) ||
             error.Contains("cannot connect to proxy", StringComparison.OrdinalIgnoreCase)))
        {
            return $"VPN route unavailable: '{route}'. {error}";
        }

        return error;
    }

    public static void Apply(OptionSet options, string? configuration, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return;

        var matches = Read(configuration).Where(route => route.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count != 1 || !Uri.TryCreate(matches[0].Endpoint, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != "socks5h" || endpoint.Host is not ("127.0.0.1" or "[::1]") ||
            endpoint.Port <= 0 || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 ||
            endpoint.Fragment.Length != 0 || endpoint.AbsolutePath is not ("" or "/"))
        {
            throw new InvalidOperationException(
                $"VPN route unavailable: '{name}' needs one SOCKS5 gateway bound to 127.0.0.1 or ::1.");
        }

        options.Proxy = matches[0].Endpoint;
        // A user or system yt-dlp config could specify a different proxy or an external downloader.
        options.IgnoreConfig = true;
    }

    public static void ApplyToDownload(OptionSet options, string? configuration, string? name)
    {
        Apply(options, configuration, name);
        if (string.IsNullOrWhiteSpace(name))
            return;

        // Select protocols handled by yt-dlp itself. External media downloaders
        // can ignore a SOCKS proxy even when yt-dlp used it to fetch metadata.
        options.Downloader = "native";
        options.AddCustomOption("--match-filter", "!is_live");
        var defaultFormat = options.ExtractAudio == true ? "bestaudio/best" : "bestvideo+bestaudio/best";
        var format = string.IsNullOrWhiteSpace(options.Format) ? defaultFormat : options.Format;
        options.Format = $"({format})[protocol~='^(https?|http_dash_segments(_generator)?)$']";
    }

    private static IEnumerable<(string Name, string Endpoint)> Read(string? configuration)
    {
        foreach (var line in (configuration ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0].Length > 0 && !pair[0].Equals(Default, StringComparison.OrdinalIgnoreCase))
                yield return (pair[0], pair[1]);
        }
    }
}
