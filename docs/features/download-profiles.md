# Download Profiles System

## Overview

Download Profiles provide a powerful preset system for configuring download quality, format, and processing options. Users can choose from built-in profiles or create custom profiles tailored to their specific needs.

## Architecture

```mermaid
graph TD
    A[User Interface] --> B[ProfilesService]
    B --> C[Profile Repository]
    C --> D[SQLite Database]

    B --> E[DownloadService]
    E --> F[YoutubeDLSharp]
    F --> G[yt-dlp Options]

    H[Subscription Service] --> B
    I[Channel Settings] --> B
```

## Core Components

### DownloadProfile Model
**Location**: `/src/MakeItOffline/Models/Data/DownloadProfile.cs`

```csharp
public class DownloadProfile
{
    // Basic Properties
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }

    // Video Settings
    public string? VideoQuality { get; set; }  // "1080", "720", "best", etc.
    public string? Format { get; set; }        // "mp4", "mkv", "webm"

    // Audio Settings
    public bool AudioOnly { get; set; }
    public string? AudioFormat { get; set; }   // "mp3", "m4a", "opus"
    public string? AudioQuality { get; set; }  // "192", "128", "best"

    // Embedding Options
    public bool EmbedSubtitles { get; set; }
    public bool EmbedThumbnail { get; set; }
    public bool EmbedMetadata { get; set; }

    // Advanced Options
    public string? OutputTemplate { get; set; }
    public string? CustomArguments { get; set; }

    // System Properties
    public bool IsBuiltIn { get; set; }
    public bool IsDefault { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

### ProfilesService
**Location**: `/src/MakeItOffline/Services/ProfilesService.cs`

```csharp
public interface IProfilesService
{
    Task<IEnumerable<DownloadProfile>> GetAllProfilesAsync();
    Task<DownloadProfile?> GetProfileByIdAsync(int id);
    Task<DownloadProfile> CreateProfileAsync(DownloadProfile profile);
    Task<DownloadProfile> UpdateProfileAsync(DownloadProfile profile);
    Task DeleteProfileAsync(int id);
    Task<DownloadProfile> SetDefaultProfileAsync(int id);
    string GenerateYtDlpOptions(DownloadProfile profile);
}
```

## Built-in Profiles

### Default Profiles

| Profile Name | Video Quality | Audio Quality | Format | Use Case |
|-------------|--------------|---------------|---------|----------|
| **Best Quality** | Best available | Best available | MP4 | Maximum quality, archival |
| **1080p HD** | 1920×1080 | 192 kbps AAC | MP4 | Full HD, balanced |
| **720p HD** | 1280×720 | 128 kbps AAC | MP4 | Good quality, smaller files |
| **480p SD** | 854×480 | 128 kbps AAC | MP4 | Mobile devices, low bandwidth |
| **360p Low** | 640×360 | 96 kbps AAC | MP4 | Minimum quality, smallest files |
| **Audio Only** | - | Best available | MP3 | Podcasts, music |
| **Audio (High)** | - | 320 kbps | MP3 | High quality audio |
| **Audio (Medium)** | - | 192 kbps | MP3 | Balanced audio quality |

### Special Purpose Profiles

| Profile Name | Configuration | Purpose |
|------------|--------------|---------|
| **Archive Master** | Best + all metadata + subs | Complete preservation |
| **Mobile Optimized** | 720p H.264 + AAC | Compatible with all devices |
| **Quick Preview** | 480p, first 60 seconds | Sample videos quickly |
| **Thumbnail Gallery** | Thumbnails only | Visual library |
| **Subtitles Only** | No video/audio, just subs | Text extraction |

## Profile Configuration

### Video Quality Options

```csharp
public enum VideoQualityPreset
{
    Best,       // Maximum available quality
    UHD_4K,     // 2160p (3840×2160)
    QHD_1440p,  // 1440p (2560×1440)
    FHD_1080p,  // 1080p (1920×1080)
    HD_720p,    // 720p (1280×720)
    SD_480p,    // 480p (854×480)
    LD_360p,    // 360p (640×360)
    Worst       // Minimum available quality
}
```

### Format Selection

```csharp
// yt-dlp format string generation
private string BuildFormatString(DownloadProfile profile)
{
    if (profile.AudioOnly)
    {
        return "bestaudio/best";
    }

    return profile.VideoQuality switch
    {
        "best" => "bestvideo+bestaudio/best",
        "worst" => "worstvideo+worstaudio/worst",
        var quality when int.TryParse(quality, out int height) =>
            $"bestvideo[height<={height}]+bestaudio/best[height<={height}]",
        _ => profile.VideoQuality  // Custom format string
    };
}
```

### Audio Configuration

```csharp
public class AudioSettings
{
    public string Format { get; set; }     // mp3, m4a, opus, flac, wav
    public int Bitrate { get; set; }       // 64-320 kbps
    public int SampleRate { get; set; }    // 44100, 48000 Hz
    public bool Normalize { get; set; }    // Volume normalization
    public bool RemoveSilence { get; set; } // Trim silence
}
```

## Creating Custom Profiles

### Profile Builder UI

```csharp
public class ProfileBuilder
{
    private DownloadProfile _profile = new();

    public ProfileBuilder WithName(string name)
    {
        _profile.Name = name;
        return this;
    }

    public ProfileBuilder WithVideoQuality(string quality)
    {
        _profile.VideoQuality = quality;
        return this;
    }

    public ProfileBuilder WithAudioSettings(string format, string quality)
    {
        _profile.AudioFormat = format;
        _profile.AudioQuality = quality;
        return this;
    }

    public ProfileBuilder WithEmbedOptions(bool subs, bool thumb, bool metadata)
    {
        _profile.EmbedSubtitles = subs;
        _profile.EmbedThumbnail = thumb;
        _profile.EmbedMetadata = metadata;
        return this;
    }

    public DownloadProfile Build() => _profile;
}
```

### Example Custom Profiles

```csharp
// Gaming content profile
var gamingProfile = new ProfileBuilder()
    .WithName("Gaming Videos")
    .WithVideoQuality("1080")
    .WithAudioSettings("m4a", "192")
    .WithEmbedOptions(false, true, true)
    .Build();

// Educational content profile
var educationProfile = new ProfileBuilder()
    .WithName("Lectures")
    .WithVideoQuality("720")
    .WithAudioSettings("m4a", "128")
    .WithEmbedOptions(true, false, true)  // Include subtitles
    .Build();

// Music videos profile
var musicProfile = new ProfileBuilder()
    .WithName("Music Videos")
    .WithVideoQuality("best")
    .WithAudioSettings("flac", "best")
    .WithEmbedOptions(false, true, true)
    .Build();
```

## Advanced Options

### Output Templates

Profiles can specify custom filename patterns:

```csharp
public class OutputTemplates
{
    public const string Default = "%(title)s.%(ext)s";
    public const string Organized = "%(channel)s/%(upload_date)s - %(title)s.%(ext)s";
    public const string Unique = "%(title)s [%(id)s].%(ext)s";
    public const string Detailed = "%(channel)s - %(title)s (%(resolution)s).%(ext)s";
    public const string DateFirst = "%(upload_date)s - %(channel)s - %(title)s.%(ext)s";
}

// Usage in profile
profile.OutputTemplate = OutputTemplates.Organized;
```

### Custom yt-dlp Arguments

```csharp
// Add any yt-dlp command-line arguments
profile.CustomArguments = "--write-info-json --write-description --write-annotations";

// Advanced format selection
profile.CustomArguments = "-f 'bestvideo[ext=mp4]+bestaudio[ext=m4a]/best[ext=mp4]/best'";

// Rate limiting
profile.CustomArguments = "--limit-rate 500K --sleep-interval 5";
```

### Post-Processing Options

```csharp
public class PostProcessingOptions
{
    public bool ConvertVideo { get; set; }
    public string? TargetFormat { get; set; }

    public bool ExtractAudio { get; set; }
    public string? AudioFormat { get; set; }

    public bool SplitChapters { get; set; }
    public bool RemoveSourceFile { get; set; }

    public string GenerateFFmpegArgs()
    {
        var args = new List<string>();

        if (ConvertVideo)
            args.Add($"--recode-video {TargetFormat}");

        if (ExtractAudio)
            args.Add($"--extract-audio --audio-format {AudioFormat}");

        if (SplitChapters)
            args.Add("--split-chapters");

        return string.Join(" ", args);
    }
}
```

## Profile Application

### Apply to Single Download

```csharp
public async Task DownloadWithProfileAsync(string url, int profileId)
{
    var profile = await _profilesService.GetProfileByIdAsync(profileId);
    var options = new DownloadOptions
    {
        Profile = profile,
        YtDlpArguments = profile.ToYtDlpOptions()
    };

    await _downloadService.AddDownloadAsync(url, options);
}
```

### Apply to Subscriptions

```csharp
public async Task SetChannelProfileAsync(int channelId, int profileId)
{
    var channel = await _channelRepository.GetByIdAsync(channelId);
    var profile = await _profilesService.GetProfileByIdAsync(profileId);

    channel.DefaultProfileId = profileId;
    channel.DefaultProfile = profile;

    await _channelRepository.UpdateAsync(channel);
}
```

### Bulk Application

```csharp
public async Task ApplyProfileToQueueAsync(int profileId, List<int> downloadIds)
{
    var profile = await _profilesService.GetProfileByIdAsync(profileId);

    foreach (var downloadId in downloadIds)
    {
        var item = await _queueManager.GetItemAsync(downloadId);
        item.Options.Profile = profile;
        await _queueManager.UpdateItemAsync(item);
    }
}
```

## Profile Management

### Import/Export

```csharp
// Export profile to JSON
public async Task<string> ExportProfileAsync(int profileId)
{
    var profile = await GetProfileByIdAsync(profileId);
    return JsonSerializer.Serialize(profile, new JsonSerializerOptions
    {
        WriteIndented = true
    });
}

// Import profile from JSON
public async Task<DownloadProfile> ImportProfileAsync(string json)
{
    var profile = JsonSerializer.Deserialize<DownloadProfile>(json);
    profile.Id = 0;  // Reset ID for new profile
    profile.IsBuiltIn = false;
    return await CreateProfileAsync(profile);
}
```

### Profile Validation

```csharp
public class ProfileValidator
{
    public ValidationResult Validate(DownloadProfile profile)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(profile.Name))
            errors.Add("Profile name is required");

        if (profile.VideoQuality != null)
        {
            if (!IsValidQuality(profile.VideoQuality))
                errors.Add($"Invalid video quality: {profile.VideoQuality}");
        }

        if (profile.AudioOnly && string.IsNullOrEmpty(profile.AudioFormat))
            errors.Add("Audio format required for audio-only profile");

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }
}
```

## Performance Considerations

### Profile Caching

```csharp
public class ProfileCache
{
    private readonly IMemoryCache _cache;
    private const string CacheKeyPrefix = "profile_";

    public async Task<DownloadProfile?> GetProfileAsync(int id)
    {
        var cacheKey = $"{CacheKeyPrefix}{id}";

        if (_cache.TryGetValue<DownloadProfile>(cacheKey, out var cached))
            return cached;

        var profile = await _repository.GetByIdAsync(id);
        if (profile != null)
        {
            _cache.Set(cacheKey, profile, TimeSpan.FromMinutes(30));
        }

        return profile;
    }
}
```

### Optimized Format Selection

```csharp
// Pre-compile format strings for better performance
private static readonly Dictionary<string, string> FormatCache = new()
{
    ["1080p"] = "bestvideo[height<=1080]+bestaudio/best[height<=1080]",
    ["720p"] = "bestvideo[height<=720]+bestaudio/best[height<=720]",
    ["480p"] = "bestvideo[height<=480]+bestaudio/best[height<=480]",
    ["audio"] = "bestaudio/best"
};
```

## Testing

### Unit Tests

```csharp
[Fact]
public void ToYtDlpOptions_VideoProfile_GeneratesCorrectOptions()
{
    // Arrange
    var profile = new DownloadProfile
    {
        Name = "Test",
        VideoQuality = "1080",
        Format = "mp4",
        EmbedSubtitles = true
    };

    // Act
    var options = profile.ToYtDlpOptions();

    // Assert
    Assert.Contains("-f bestvideo[height<=1080]+bestaudio", options);
    Assert.Contains("--merge-output-format mp4", options);
    Assert.Contains("--embed-subs", options);
}
```

### Integration Tests

```csharp
[Fact]
public async Task ApplyProfile_ToDownload_UsesCorrectSettings()
{
    // Arrange
    var profile = await CreateTestProfile();
    var downloadService = CreateDownloadService();

    // Act
    var download = await downloadService.AddDownloadAsync(
        "https://youtube.com/watch?v=test",
        new DownloadOptions { Profile = profile }
    );

    // Assert
    Assert.Equal(profile.VideoQuality, download.Options.VideoQuality);
    Assert.Equal(profile.Format, download.Options.Format);
}
```

## Future Enhancements

### Planned Features

1. **Smart Profiles**: Auto-select based on content type
2. **Conditional Profiles**: Different settings based on video properties
3. **Profile Scheduling**: Use different profiles at different times
4. **Cloud Sync**: Sync profiles across devices
5. **Community Profiles**: Share profiles with other users

### AI-Enhanced Profiles

```csharp
// Future: AI-based profile recommendations
public class SmartProfileSelector
{
    public async Task<DownloadProfile> RecommendProfileAsync(VideoMetadata metadata)
    {
        // Analyze video properties
        var duration = metadata.Duration;
        var resolution = metadata.Resolution;
        var contentType = await DetectContentType(metadata);

        // Recommend appropriate profile
        return contentType switch
        {
            "music" => GetMusicProfile(),
            "podcast" => GetPodcastProfile(),
            "tutorial" => GetTutorialProfile(),
            _ => GetDefaultProfile()
        };
    }
}
```

---

*Last updated: October 2024 | Version 0.2.0-beta*