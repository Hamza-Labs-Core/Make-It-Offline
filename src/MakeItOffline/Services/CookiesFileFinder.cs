using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace MakeItOffline.Avalonia.Services;

/// <summary>A cookies.txt found on disk. <see cref="HasSite"/>: it holds cookies for the site that was asked about.</summary>
public sealed record CookiesFileCandidate(string Path, string FolderName, DateTime Modified, bool HasSite);

/// <summary>
/// Looks for cookies files the user exported from a browser (cookies.txt, Netscape format) in the folders browsers
/// save to: Downloads, Desktop and Documents. Only the top of each folder is searched, and only text files.
/// </summary>
public sealed class CookiesFileFinder
{
    /// <summary>Files bigger than this are not cookies exports.</summary>
    internal const long MaxFileSize = 20 * 1024 * 1024;

    /// <summary>At most this many text files are opened in one folder, so a folder full of text files stays fast.</summary>
    internal const int MaxFilesPerFolder = 300;

    private readonly IReadOnlyList<string> _folders;
    private readonly ILoggerService _logger;

    public CookiesFileFinder(IReadOnlyList<string>? folders = null, ILoggerService? logger = null)
    {
        _folders = folders ?? DefaultFolders(BrowserLocations.FromEnvironment().Home);
        _logger = logger ?? LoggerService.ForContext<CookiesFileFinder>();
    }

    public static IReadOnlyList<string> DefaultFolders(string home) =>
    [
        Path.Combine(home, "Downloads"),
        Path.Combine(home, "Desktop"),
        Path.Combine(home, "Documents")
    ];

    /// <summary>The folders searched, by name, for telling the user where the app looked.</summary>
    public IEnumerable<string> FolderNames => _folders.Select(Path.GetFileName).OfType<string>();

    /// <summary>
    /// The cookies files found, best first: those with cookies for <paramref name="site"/> (a domain like
    /// youtube.com), then the newest.
    /// </summary>
    public IReadOnlyList<CookiesFileCandidate> Find(string? site)
    {
        var watch = Stopwatch.StartNew();
        var domain = NormalizeDomain(site);
        var found = new List<CookiesFileCandidate>();
        foreach (var folder in _folders)
        {
            if (!Directory.Exists(folder))
                continue;
            try
            {
                var files = new DirectoryInfo(folder).EnumerateFiles("*.txt")
                    .Where(f => f.Length is > 0 and <= MaxFileSize)
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Take(MaxFilesPerFolder);
                foreach (var file in files)
                {
                    if (Inspect(file.FullName, domain) is { } hasSite)
                        found.Add(new CookiesFileCandidate(file.FullName, Path.GetFileName(folder), file.LastWriteTime, hasSite));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning("Could not look for cookies files in a folder: {ErrorType}: {Message}", ex.GetType().Name, ex.Message);
            }
        }

        _logger.LogInformation("Cookies files found in {Ms} ms: {Count}, with the site's cookies: {WithSite}",
            watch.ElapsedMilliseconds, found.Count, found.Count(f => f.HasSite));
        return found.OrderByDescending(f => f.HasSite).ThenByDescending(f => f.Modified).ToList();
    }

    /// <summary>
    /// Null when the file is not a cookies export; otherwise whether it has a cookie for <paramref name="domain"/>
    /// (always false when no domain is given).
    /// </summary>
    internal static bool? Inspect(string path, string? domain)
    {
        try
        {
            using var reader = new StreamReader(path);
            var isCookies = false;
            var hasSite = false;
            var lineNumber = 0;
            while (reader.ReadLine() is { } line)
            {
                lineNumber++;
                if (lineNumber == 1 && (line.StartsWith("# Netscape HTTP Cookie File", StringComparison.OrdinalIgnoreCase) ||
                                        line.StartsWith("# HTTP Cookie File", StringComparison.OrdinalIgnoreCase)))
                {
                    isCookies = true;
                    if (domain == null)
                        return true;
                    continue;
                }

                if (CookieDomain(line) is not { } cookieDomain)
                {
                    // A text file that has no cookie line near its top is something else
                    if (!isCookies && lineNumber >= 20 && line.Length > 0 && !line.StartsWith('#'))
                        return null;
                    continue;
                }

                isCookies = true;
                if (domain == null)
                    return true;
                if (cookieDomain.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
                    cookieDomain.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase))
                {
                    hasSite = true;
                    break;
                }
            }

            return isCookies ? hasSite : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The domain of a cookies.txt line: seven tab-separated fields, the first the domain.</summary>
    private static string? CookieDomain(string line)
    {
        if (line.StartsWith("#HttpOnly_", StringComparison.Ordinal))
            line = line["#HttpOnly_".Length..];
        else if (line.StartsWith('#'))
            return null;
        var fields = line.Split('\t');
        return fields.Length == 7 && fields[0].Length > 0 ? fields[0].TrimStart('.') : null;
    }

    /// <summary>"https://www.youtube.com/watch" and "www.youtube.com" both become "youtube.com".</summary>
    internal static string? NormalizeDomain(string? site)
    {
        if (string.IsNullOrWhiteSpace(site))
            return null;
        var text = site.Trim();
        var host = Uri.TryCreate(text.Contains("://", StringComparison.Ordinal) ? text : "https://" + text, UriKind.Absolute, out var uri)
            ? uri.Host
            : text;
        host = host.TrimStart('.').ToLowerInvariant();
        return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host.Length == 0 ? null : host;
    }
}
