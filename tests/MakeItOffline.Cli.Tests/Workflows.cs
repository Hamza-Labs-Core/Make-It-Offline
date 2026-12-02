using System.Text.Json;

namespace MakeItOffline.Cli.Tests;

/// <summary>
/// Files that tests need.
/// </summary>
internal static class Workflows
{
    /// <summary>
    /// An export of Tartube with one channel and one video; with <paramref name="folder"/>, the channel sits in a
    /// Tartube folder of that name, next to the system folder "All Videos".
    /// </summary>
    public static async Task<string> WriteTartubeExportAsync(AppFixture app, string name, string? folder = null)
    {
        var video = new
        {
            type = "video",
            dbid = 2,
            name = $"Video of {name}",
            source = $"https://www.youtube.com/watch?v={name.PadRight(11, '0')}",
            vid = name.PadRight(11, '0'),
            dl_flag = false
        };
        var channel = new
        {
            type = "channel",
            dbid = 1,
            name = $"Channel of {name}",
            source = $"https://www.youtube.com/@{name}",
            db_dict = new Dictionary<string, object> { ["2"] = video }
        };
        var top = folder == null
            ? new Dictionary<string, object> { ["1"] = channel }
            : new Dictionary<string, object>
            {
                ["3"] = new { type = "folder", dbid = 3, name = "All Videos", fixed_flag = true, db_dict = new Dictionary<string, object>() },
                ["4"] = new { type = "folder", dbid = 4, name = folder, db_dict = new Dictionary<string, object> { ["1"] = channel } }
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
