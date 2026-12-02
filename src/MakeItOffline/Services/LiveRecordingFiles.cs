using System;
using System.IO;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Names of recordings kept beside the finished video of a stream.
/// </summary>
public static class LiveRecordingFiles
{
    /// <summary>What is added to the video's name: "Talk (live recording).ts" goes with "Talk.mp4".</summary>
    public const string Suffix = " (live recording)";

    /// <summary>The name a recording is kept under beside the finished video, in the same folder.</summary>
    public static string AsideName(string recording)
    {
        var folder = Path.GetDirectoryName(recording) ?? string.Empty;
        var name = Path.GetFileNameWithoutExtension(recording);
        var extension = Path.GetExtension(recording);
        var aside = Path.Combine(folder, name + Suffix + extension);
        for (var i = 2; File.Exists(aside); i++)
            aside = Path.Combine(folder, $"{name}{Suffix} {i}{extension}");
        return aside;
    }

    /// <summary>The video name a kept recording belongs to ("Talk (live recording)" → "Talk"), or null.</summary>
    public static string? OwnerName(string nameWithoutExtension)
    {
        var index = nameWithoutExtension.LastIndexOf(Suffix, StringComparison.OrdinalIgnoreCase);
        return index > 0 ? nameWithoutExtension[..index] : null;
    }
}
