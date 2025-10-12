using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.UI.Tests.Fixtures;

/// <summary>
/// Generates realistic test data for integration tests.
/// </summary>
public static class TestDataGenerator
{
    public static Video CreateTestVideo(string title, Avalonia.Models.Data.DownloadStatus status = Avalonia.Models.Data.DownloadStatus.Complete)
    {
        return new Video
        {
            Url = $"https://youtube.com/watch?v={Guid.NewGuid():N}",
            Title = title,
            Description = $"Test description for {title}",
            ThumbnailUrl = "https://example.com/thumb.jpg",
            Duration = TimeSpan.FromMinutes(10),
            UploadDate = DateTime.UtcNow.AddDays(-7),
            Uploader = "Test Channel",
            ViewCount = 1000,
            LikeCount = 50,
            Status = status,
            FilePath = status == Avalonia.Models.Data.DownloadStatus.Complete ? $"/downloads/{title}.mp4" : null,
            FileSizeBytes = status == Avalonia.Models.Data.DownloadStatus.Complete ? 104857600 : null, // 100MB
            CreatedAt = DateTime.UtcNow,
            DownloadedAt = status == Avalonia.Models.Data.DownloadStatus.Complete ? DateTime.UtcNow : null
        };
    }

    public static Channel CreateTestChannel(string name, bool isSubscribed = true)
    {
        return new Channel
        {
            Name = name,
            Url = $"https://youtube.com/channel/{Guid.NewGuid():N}",
            ChannelId = Guid.NewGuid().ToString("N"),
            Description = $"Test channel: {name}",
            ThumbnailUrl = "https://example.com/channel-thumb.jpg",
            IsSubscribed = isSubscribed,
            AutoDownload = isSubscribed,
            LastChecked = DateTime.UtcNow.AddHours(-1),
            CreatedAt = DateTime.UtcNow
        };
    }

    public static Playlist CreateTestPlaylist(string name, bool isSubscribed = true)
    {
        return new Playlist
        {
            Name = name,
            Url = $"https://youtube.com/playlist?list={Guid.NewGuid():N}",
            PlaylistId = Guid.NewGuid().ToString("N"),
            Description = $"Test playlist: {name}",
            ThumbnailUrl = "https://example.com/playlist-thumb.jpg",
            IsSubscribed = isSubscribed,
            AutoDownload = isSubscribed,
            LastChecked = DateTime.UtcNow.AddHours(-1),
            CreatedAt = DateTime.UtcNow
        };
    }

    public static DownloadItem CreateDownloadItem(string title, Avalonia.Models.DownloadStatus status)
    {
        return new DownloadItem
        {
            Url = $"https://youtube.com/watch?v={Guid.NewGuid():N}",
            Title = title,
            Status = status,
            Progress = status == Avalonia.Models.DownloadStatus.Complete ? 100 :
                       status == Avalonia.Models.DownloadStatus.Downloading ? 45.5 : 0,
            AddedDate = DateTime.Now,
            CompletedDate = status == Avalonia.Models.DownloadStatus.Complete ? DateTime.Now : null
        };
    }
}
