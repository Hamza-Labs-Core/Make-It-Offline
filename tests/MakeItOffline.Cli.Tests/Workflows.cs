using System.Text.Json;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Files that tests need.
/// </summary>
internal static class Workflows
{
    /// <summary>
    /// A Tartube import makes the app download into Tartube's downloads folder when it exists (as it does for users
    /// moving over). Tests that import put the test's download folder back, so later downloads land where they look.
    /// </summary>
    public static async Task RestoreDownloadFolderAsync(AppFixture app)
    {
        await app.RunAsync("vm", "set", "MainWindow.Settings.DownloadFolder", app.Downloads);
        await app.RunAsync("vm", "run", "MainWindow.SaveSettings");
    }

    /// <summary>
    /// An export of Tartube with one channel and one video, and one more video for each Tartube flag given
    /// (such as "fav_flag" or "waiting_flag"), titled "Video of {name} {flag}".
    /// </summary>
    public static Task<string> WriteTartubeExportAsync(AppFixture app, string name, params string[] flags) =>
        WriteTartubeExportAsync(app, name, null, flags);

    /// <summary>
    /// An export of Tartube with one channel and one video; with <paramref name="folder"/>, the channel sits in a
    /// Tartube folder of that name, next to the system folder "All Videos".
    /// </summary>
    public static Task<string> WriteTartubeExportAsync(AppFixture app, string name, string folder) =>
        WriteTartubeExportAsync(app, name, folder, []);

    private static async Task<string> WriteTartubeExportAsync(AppFixture app, string name, string? folder, string[] flags)
    {
        var videos = new Dictionary<string, object>
        {
            ["2"] = new Dictionary<string, object>
            {
                ["type"] = "video",
                ["dbid"] = 2,
                ["name"] = $"Video of {name}",
                ["source"] = $"https://www.youtube.com/watch?v={name.PadRight(11, '0')}",
                ["vid"] = name.PadRight(11, '0'),
                ["dl_flag"] = false
            }
        };
        for (var i = 0; i < flags.Length; i++)
        {
            var dbId = i + 3;
            var id = $"{name}{dbId}".PadRight(11, '0');
            videos[dbId.ToString()] = new Dictionary<string, object>
            {
                ["type"] = "video",
                ["dbid"] = dbId,
                ["name"] = $"Video of {name} {flags[i]}",
                ["source"] = $"https://www.youtube.com/watch?v={id}",
                ["vid"] = id,
                ["dl_flag"] = false,
                [flags[i]] = true
            };
        }

        var channel = new
        {
            type = "channel",
            dbid = 1,
            name = $"Channel of {name}",
            source = $"https://www.youtube.com/@{name}",
            db_dict = videos
        };
        var top = folder == null
            ? new Dictionary<string, object> { ["1"] = channel }
            : new Dictionary<string, object>
            {
                ["1000"] = new { type = "folder", dbid = 1000, name = "All Videos", fixed_flag = true, db_dict = new Dictionary<string, object>() },
                ["1001"] = new { type = "folder", dbid = 1001, name = folder, db_dict = new Dictionary<string, object> { ["1"] = channel } }
            };
        var export = new
        {
            script_name = "tartube",
            script_version = "2.5.0",
            file_type = "db_export",
            db_dict = top
        };

        var path = Path.Combine(app.Root, $"{name}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(export));
        return path;
    }

    /// <summary>
    /// A synthetic Google Takeout subscriptions.csv: a header, one row per channel, and a line that is not a channel.
    /// </summary>
    public static async Task<string> WriteTakeoutCsvAsync(AppFixture app, string name, params (string Title, string ChannelId)[] channels)
    {
        var lines = new List<string> { "Channel Id,Channel Url,Channel Title" };
        lines.AddRange(channels.Select(c => $"{c.ChannelId},http://www.youtube.com/channel/{c.ChannelId},\"{c.Title}\""));
        lines.Add("this line is, not a channel");
        var path = Path.Combine(app.Root, $"{name}-subscriptions.csv");
        await File.WriteAllLinesAsync(path, lines);
        return path;
    }

    /// <summary>
    /// A sound file of some seconds, because the player needs something real to play.
    /// </summary>
    public static async Task<string> WriteSoundAsync(AppFixture app, int seconds)
    {
        const int rate = 8000;
        var samples = new byte[rate * seconds];
        Array.Fill(samples, (byte)128);

        var path = Path.Combine(app.Downloads, "sound.wav");
        await using var writer = new BinaryWriter(File.Create(path));
        writer.Write("RIFF"u8);
        writer.Write(36 + samples.Length);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate);
        writer.Write((short)1);
        writer.Write((short)8);
        writer.Write("data"u8);
        writer.Write(samples.Length);
        writer.Write(samples);
        return path;
    }
}
