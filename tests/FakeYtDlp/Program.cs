using System.Text.Json;

namespace FakeYtDlp;

/// <summary>
/// Stands in for yt-dlp in tests, so that they are fast and need no network.
/// What it does depends on the URL: "fail" fails, "slow" takes its time, "list=", "/@" and "/channel/UC…" are
/// playlists and channels.
/// </summary>
internal static class Program
{
    private const int EntriesPerChannel = 3;

    public static async Task<int> Main(string[] args)
    {
        Log(args);

        if (args.Contains("--version"))
        {
            Console.WriteLine("2026.01.01");
            return 0;
        }

        if (args.Contains("-U") || args.Contains("--update"))
        {
            Console.WriteLine("yt-dlp is up to date (2026.01.01)");
            return 0;
        }

        var url = args.LastOrDefault(a => a.StartsWith("http", StringComparison.Ordinal));
        if (url == null)
        {
            await Console.Error.WriteLineAsync("ERROR: You must provide at least one URL.");
            return 2;
        }

        if (url.Contains("fail", StringComparison.Ordinal))
        {
            await Console.Error.WriteLineAsync("ERROR: [youtube] This fake video always fails");
            return 1;
        }

        var error = GetId(url) switch
        {
            "@deletedcheck" => "ERROR: [youtube:tab] This channel does not exist",
            "deleted0001" => "ERROR: [youtube] This video has been deleted",
            "blocked0001" => "ERROR: [youtube] Unable to download video data: HTTP Error 403: Forbidden",
            "offline0001" => "ERROR: [youtube] Connection timed out",
            "provider001" => "ERROR: [youtube] Unable to download video data: HTTP Error 503: Service Unavailable",
            _ => null
        };
        var blockedProxyFile = Environment.GetEnvironmentVariable("FAKE_YTDLP_BLOCK_PROXY_FILE");
        var blockedProxy = string.IsNullOrEmpty(blockedProxyFile) || !File.Exists(blockedProxyFile)
            ? null
            : File.ReadAllText(blockedProxyFile).Trim();
        if (GetId(url) == "cycle0001" && !string.IsNullOrEmpty(blockedProxy) && GetOption(args, "--proxy") == blockedProxy)
        {
            error = "ERROR: [youtube] Unable to download video data: HTTP Error 403: Forbidden";
        }
        // Videos whose ID starts with "login" need a site login, given in a config file (--config-locations)
        if (error == null && GetId(url).StartsWith("login", StringComparison.Ordinal) && !HasLogin(args))
        {
            error = "ERROR: [vimeo] This video is only available for registered users. " +
                    "Use --cookies, --username and --password, or --netrc to provide account credentials";
        }

        if (error != null)
        {
            await Console.Error.WriteLineAsync(error);
            return 1;
        }

        if (args.Any(a => a is "-J" or "--dump-single-json" or "-j" or "--dump-json"))
        {
            Console.WriteLine(Describe(url));
            return 0;
        }

        return await DownloadAsync(args, url);
    }

    private static string Describe(string url)
    {
        var channelId = ChannelId(url);
        if (!url.Contains("/@", StringComparison.Ordinal) && !url.Contains("list=", StringComparison.Ordinal) && channelId == null)
        {
            return JsonSerializer.Serialize(Video(GetId(url)));
        }

        // Names of fake channels and playlists start their video IDs; a /channel/UC… channel uses the end of its ID
        var name = channelId ?? url.Split("/@").Last().Split("list=").Last().Split('/')[0].Split('&')[0];
        var prefix = channelId == null ? name : channelId[^9..];
        var entries = Enumerable.Range(1, EntriesPerChannel).Select(i => Video($"{prefix}{i}".PadLeft(11, '0')[..11]));
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["_type"] = "playlist",
            ["id"] = name,
            ["title"] = $"Fake {name}",
            ["uploader"] = $"Fake {name}",
            ["channel_id"] = name,
            ["webpage_url"] = url,
            ["entries"] = entries.ToArray()
        });
    }

    /// <summary>The UC… ID of a /channel/ address, or null.</summary>
    private static string? ChannelId(string url)
    {
        const string marker = "/channel/";
        var index = url.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return null;
        }

        var id = url[(index + marker.Length)..].Split('/', '?', '&')[0];
        return id.StartsWith("UC", StringComparison.Ordinal) && id.Length == 24 ? id : null;
    }

    private static Dictionary<string, object?> Video(string id)
    {
        return new Dictionary<string, object?>
        {
            ["_type"] = "video",
            ["id"] = id,
            ["title"] = $"Fake video {id}",
            ["ext"] = "mp4",
            ["format"] = "1080p",
            ["duration"] = 10800,
            ["uploader"] = "Fake uploader",
            ["webpage_url"] = $"https://www.youtube.com/watch?v={id}",
            ["view_count"] = 1000,
            ["like_count"] = 10
        };
    }

    private static async Task<int> DownloadAsync(string[] args, string url)
    {
        var id = GetId(url);
        var template = GetOption(args, "-o") ?? GetOption(args, "--output") ?? "%(title)s.%(ext)s";
        var path = Path.GetFullPath(template
            .Replace("%(title)s", $"Fake video {id}", StringComparison.Ordinal)
            .Replace("%(ext)s", "mp4", StringComparison.Ordinal)
            .Replace("%(id)s", id, StringComparison.Ordinal));
        var steps = url.Contains("slow", StringComparison.Ordinal) ? 400 : 4;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Like yt-dlp: asking for a value with --print makes it silent
        var isQuiet = args.Contains("--print") && !args.Contains("--no-quiet");
        if (!isQuiet)
        {
            Console.WriteLine($"[download] Destination: {path}");
        }

        if (id.StartsWith("resume", StringComparison.Ordinal))
        {
            var partial = path + ".part";
            var continueDownload = args.LastOrDefault(arg => arg is "--continue" or "--no-continue" or "--force-overwrites");
            await using (var stream = new FileStream(partial,
                continueDownload is "--no-continue" or "--force-overwrites" ? FileMode.Create : FileMode.Append,
                FileAccess.Write, FileShare.Read))
            {
                const int blockSize = 1024;
                const int blocks = 80;
                var content = new byte[blockSize];
                Random.Shared.NextBytes(content);
                for (var block = stream.Length / blockSize; block < blocks; block++)
                {
                    await stream.WriteAsync(content);
                    await stream.FlushAsync();
                    await Task.Delay(100);
                }
            }
            File.Move(partial, path, overwrite: true);
            WriteFinalPath(args, path);
            Console.WriteLine($"outfile: {path}");
            return 0;
        }

        for (var step = 1; step <= steps; step++)
        {
            if (!isQuiet || args.Contains("--progress"))
            {
                Console.WriteLine($"[download] {100.0 * step / steps,5:0.0}% of 1.00MiB at 2.00MiB/s ETA 00:01");
            }

            await Task.Delay(100);
        }

        // "brokenpart": an earlier, unfinished download left a damaged video part. yt-dlp reuses it
        // ("has already been downloaded") and FFmpeg fails in every container; once deleted, it downloads again
        if (id.StartsWith("brokenpart", StringComparison.Ordinal))
        {
            var part = Path.ChangeExtension(path, null) + ".f401.mp4";
            var target = Path.ChangeExtension(path, GetOption(args, "--merge-output-format") ?? "webm");
            if (File.Exists(part))
            {
                Console.WriteLine($"[download] {part} has already been downloaded");
                Console.WriteLine($"[Merger] Merging formats into \"{target}\"");
                await Console.Error.WriteLineAsync("ERROR: Conversion failed!");
                return 1;
            }

            Console.WriteLine($"[download] Destination: {part}");
            Console.WriteLine($"[Merger] Merging formats into \"{target}\"");
            path = target;
        }

        // "mergebad": FFmpeg cannot merge this video and audio into WebM, only into MKV
        if (id.StartsWith("mergebad", StringComparison.Ordinal))
        {
            var mkv = GetOption(args, "--merge-output-format") == "mkv";
            path = Path.ChangeExtension(path, mkv ? "mkv" : "webm");
            Console.WriteLine($"[Merger] Merging formats into \"{path}\"");
            if (!mkv)
            {
                await Console.Error.WriteLineAsync("ERROR: Conversion failed!");
                return 1;
            }
        }

        // Like yt-dlp with SponsorBlock: the segments are looked up, then marked as chapters or cut out
        var sponsorBlock = GetOption(args, "--sponsorblock-remove") != null ? "Removing" : GetOption(args, "--sponsorblock-mark") != null ? "Marking" : null;
        if (sponsorBlock != null)
        {
            Console.WriteLine($"[SponsorBlock] Found 2 segments in the SponsorBlock database");
            Console.WriteLine($"[ModifyChapters] {sponsorBlock} 2 SponsorBlock segments");
        }

        await File.WriteAllBytesAsync(path, new byte[1024]);
        WriteFinalPath(args, path);

        // How yt-dlp reports the finished file to the application
        Console.WriteLine($"outfile: {path}");
        return 0;
    }

    /// <summary>
    /// Like yt-dlp's "--print-to-file after_move:filepath FILE": appends the final path to FILE in UTF-8.
    /// </summary>
    private static void WriteFinalPath(string[] args, string path)
    {
        for (var index = 0; index + 2 < args.Length; index++)
        {
            if (args[index] == "--print-to-file" && args[index + 1] == "after_move:filepath")
                File.AppendAllText(args[index + 2], path + Environment.NewLine, new System.Text.UTF8Encoding(false));
        }
    }

    private static string GetId(string url) => url.Split("v=").Last().Split('/').Last().Split('&')[0];

    private static string? GetOption(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    /// <summary>A config file named by --config-locations holds a username and a password.</summary>
    private static bool HasLogin(string[] args)
    {
        var config = GetOption(args, "--config-locations");
        if (string.IsNullOrEmpty(config) || !File.Exists(config))
        {
            return false;
        }

        var lines = File.ReadAllLines(config);
        return lines.Any(l => l.StartsWith("--username ", StringComparison.Ordinal))
            && lines.Any(l => l.StartsWith("--password ", StringComparison.Ordinal));
    }

    private static void Log(string[] args)
    {
        var file = Environment.GetEnvironmentVariable("FAKE_YTDLP_LOG");
        if (string.IsNullOrEmpty(file))
        {
            return;
        }

        // Several downloads can run at the same time
        using var stream = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        using var writer = new StreamWriter(stream);
        writer.WriteLine(string.Join(' ', args));
    }
}
