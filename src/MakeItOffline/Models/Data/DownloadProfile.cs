using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Entity representing a download profile (quality preset)
/// </summary>
public class DownloadProfile
{
    public int Id { get; set; }

    /// <summary>
    /// Profile name (e.g., "1080p Best", "Audio Only")
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Video format (e.g., "mp4", "mkv", "webm")
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Video quality selector (e.g., "1080", "720", "best", "worst")
    /// </summary>
    public string? VideoQuality { get; set; }

    /// <summary>
    /// Audio quality selector (e.g., "192", "128", "best")
    /// </summary>
    public string? AudioQuality { get; set; }

    /// <summary>
    /// Whether to download audio only
    /// </summary>
    public bool AudioOnly { get; set; }

    /// <summary>
    /// Audio format for audio-only downloads (e.g., "mp3", "m4a", "opus")
    /// </summary>
    public string? AudioFormat { get; set; }

    /// <summary>
    /// Whether to embed subtitles
    /// </summary>
    public bool EmbedSubtitles { get; set; }

    /// <summary>
    /// Whether to embed thumbnail as video cover
    /// </summary>
    public bool EmbedThumbnail { get; set; }

    /// <summary>
    /// Whether to embed metadata
    /// </summary>
    public bool EmbedMetadata { get; set; }

    /// <summary>
    /// Whether this is a built-in profile (cannot be edited or deleted)
    /// </summary>
    public bool IsBuiltIn { get; set; }

    /// <summary>
    /// Whether this is the default profile for new downloads
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Custom output template (optional)
    /// </summary>
    public string? OutputTemplate { get; set; }

    /// <summary>
    /// Additional yt-dlp arguments (advanced users)
    /// </summary>
    public string? CustomArguments { get; set; }

    /// <summary>
    /// Profile description
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// When the profile was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the profile was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    // Relationships

    /// <summary>
    /// Channels that use this profile
    /// </summary>
    public ICollection<Channel> Channels { get; set; } = new List<Channel>();

    /// <summary>
    /// Playlists that use this profile
    /// </summary>
    public ICollection<Playlist> Playlists { get; set; } = new List<Playlist>();

    /// <summary>
    /// Generate yt-dlp options from this profile
    /// </summary>
    public string ToYtDlpOptions()
    {
        var options = new List<string>();

        if (AudioOnly)
        {
            // Audio-only options
            options.Add("-x"); // Extract audio

            if (!string.IsNullOrEmpty(AudioFormat))
            {
                options.Add("--audio-format");
                options.Add(AudioFormat);
            }

            if (!string.IsNullOrEmpty(AudioQuality))
            {
                options.Add("--audio-quality");
                options.Add($"{AudioQuality}K");
            }
        }
        else
        {
            // Video options
            var formatString = BuildFormatString();
            if (!string.IsNullOrEmpty(formatString))
            {
                options.Add("-f");
                options.Add(formatString);
            }

            if (!string.IsNullOrEmpty(Format))
            {
                options.Add("--merge-output-format");
                options.Add(Format);
            }
        }

        // Embedding options
        if (EmbedSubtitles)
        {
            options.Add("--embed-subs");
        }

        if (EmbedThumbnail)
        {
            options.Add("--embed-thumbnail");
        }

        if (EmbedMetadata)
        {
            options.Add("--embed-metadata");
        }

        // Output template
        if (!string.IsNullOrEmpty(OutputTemplate))
        {
            options.Add("-o");
            options.Add(OutputTemplate);
        }

        // Custom arguments
        if (!string.IsNullOrEmpty(CustomArguments))
        {
            // Split custom arguments properly (simple split by space for now)
            var customArgs = CustomArguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            options.AddRange(customArgs);
        }

        return string.Join(" ", options);
    }

    /// <summary>
    /// Build the format selection string for yt-dlp based on quality settings
    /// </summary>
    private string BuildFormatString()
    {
        if (string.IsNullOrEmpty(VideoQuality) || VideoQuality == "best")
        {
            return "bestvideo+bestaudio/best";
        }

        if (VideoQuality == "worst")
        {
            return "worstvideo+worstaudio/worst";
        }

        // Parse resolution from quality string (e.g., "1080" or "1080p")
        var resolution = ParseResolution(VideoQuality);

        if (resolution > 0)
        {
            return $"bestvideo[height<={resolution}]+bestaudio/best[height<={resolution}]";
        }

        // If we can't parse it, use it as-is (advanced format strings)
        return VideoQuality;
    }

    /// <summary>
    /// Parse resolution from string (e.g., "1080p" -> 1080)
    /// </summary>
    private static int ParseResolution(string qualityString)
    {
        if (string.IsNullOrEmpty(qualityString))
            return 0;

        // Remove 'p' suffix and try to parse
        var resString = qualityString.TrimEnd('p', 'P');

        if (int.TryParse(resString, out var resolution))
            return resolution;

        return 0;
    }

    /// <summary>
    /// Get a user-friendly description of the profile settings
    /// </summary>
    public string GetDescription()
    {
        if (AudioOnly)
        {
            return $"Audio only ({AudioFormat ?? "best"} @ {AudioQuality ?? "best"} kbps)";
        }

        var parts = new List<string>();

        if (!string.IsNullOrEmpty(VideoQuality) && VideoQuality != "best")
            parts.Add($"{VideoQuality}p");
        else
            parts.Add("Best quality");

        if (!string.IsNullOrEmpty(Format))
            parts.Add(Format.ToUpper());

        if (EmbedSubtitles)
            parts.Add("with subtitles");

        if (EmbedThumbnail)
            parts.Add("with thumbnail");

        return string.Join(", ", parts);
    }

    /// <summary>
    /// Clone this profile to create a new one
    /// </summary>
    public DownloadProfile Clone(string newName)
    {
        return new DownloadProfile
        {
            Name = newName,
            Format = Format,
            VideoQuality = VideoQuality,
            AudioQuality = AudioQuality,
            AudioOnly = AudioOnly,
            AudioFormat = AudioFormat,
            EmbedSubtitles = EmbedSubtitles,
            EmbedThumbnail = EmbedThumbnail,
            EmbedMetadata = EmbedMetadata,
            IsBuiltIn = false,
            IsDefault = false,
            OutputTemplate = OutputTemplate,
            CustomArguments = CustomArguments,
            Description = Description,
            CreatedAt = DateTime.UtcNow
        };
    }
}
