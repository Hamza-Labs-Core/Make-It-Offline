using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Tests.Utilities;

/// <summary>
/// Utility for generating realistic test video data for performance testing
/// </summary>
public static class TestDataGenerator
{
    private static readonly Random _random = new(42); // Fixed seed for reproducibility

    private static readonly string[] _channels = new[]
    {
        "Tech Reviews", "Cooking Channel", "Gaming Zone", "Music Vibes",
        "DIY Projects", "Travel Vlogs", "Science Facts", "Comedy Central",
        "Fitness Hub", "Art Studio", "Documentary World", "News Network",
        "Education Plus", "Movie Reviews", "Sports Highlights", "Nature Explorer"
    };

    private static readonly string[] _titlePrefixes = new[]
    {
        "How to", "Top 10", "Ultimate Guide to", "Best", "Amazing",
        "Incredible", "Must See", "Understanding", "Introduction to",
        "Advanced", "Beginner's Guide to", "Complete", "Full Tutorial",
        "Everything About", "Secrets of", "Tips for"
    };

    private static readonly string[] _titleTopics = new[]
    {
        "Programming", "Cooking", "Gaming", "Music Production",
        "Photography", "Video Editing", "Web Development", "Machine Learning",
        "Digital Marketing", "Graphic Design", "3D Modeling", "Animation",
        "Data Science", "Cybersecurity", "Blockchain", "Cloud Computing"
    };

    /// <summary>
    /// Generate realistic test video data
    /// </summary>
    /// <param name="count">Number of videos to generate</param>
    /// <param name="startDate">Start date for video creation dates (default: 2 years ago)</param>
    /// <returns>List of generated videos</returns>
    public static List<Video> GenerateVideos(int count, DateTime? startDate = null)
    {
        var videos = new List<Video>(count);
        var baseDate = startDate ?? DateTime.UtcNow.AddYears(-2);
        var statuses = new[] { DownloadStatus.Complete, DownloadStatus.Queued, DownloadStatus.Downloading, DownloadStatus.Failed };

        for (int i = 0; i < count; i++)
        {
            var status = statuses[_random.Next(statuses.Length)];
            var createdAt = baseDate.AddDays(_random.Next(0, 730)); // Random date within 2 years
            var downloadedAt = status == DownloadStatus.Complete
                ? createdAt.AddMinutes(_random.Next(5, 120))
                : (DateTime?)null;

            var video = new Video
            {
                Id = i + 1,
                Url = $"https://example.com/watch?v={GenerateVideoId()}",
                Title = GenerateTitle(),
                Description = GenerateDescription(),
                Uploader = _channels[_random.Next(_channels.Length)],
                ThumbnailUrl = $"https://example.com/thumb/{GenerateVideoId()}.jpg",
                Status = status,
                CreatedAt = createdAt,
                DownloadedAt = downloadedAt,
                FileSizeBytes = status == DownloadStatus.Complete ? _random.Next(10_000_000, 500_000_000) : null,
                Duration = TimeSpan.FromSeconds(_random.Next(60, 3600)),
                FilePath = status == DownloadStatus.Complete
                    ? GenerateVideoPath(GenerateTitle())
                    : null,
                Format = "mp4",
                Quality = _random.Next(2) == 0 ? "1080p" : "720p"
            };

            videos.Add(video);
        }

        return videos;
    }

    /// <summary>
    /// Generate a batch of videos with specific status distribution
    /// </summary>
    /// <param name="count">Total number of videos</param>
    /// <param name="completePercentage">Percentage of completed videos (0-100)</param>
    /// <returns>List of generated videos</returns>
    public static List<Video> GenerateVideosWithDistribution(int count, int completePercentage = 80)
    {
        var videos = new List<Video>(count);
        var completeCount = (int)(count * (completePercentage / 100.0));
        var remainingCount = count - completeCount;

        // Generate completed videos
        for (int i = 0; i < completeCount; i++)
        {
            var video = GenerateVideos(1)[0];
            video.Id = i + 1;
            video.Status = DownloadStatus.Complete;
            video.DownloadedAt = DateTime.UtcNow.AddDays(-_random.Next(1, 365));
            video.FileSizeBytes = _random.Next(10_000_000, 500_000_000);
            video.FilePath = GenerateVideoPath(video.Title);
            videos.Add(video);
        }

        // Generate other videos
        var otherStatuses = new[] { DownloadStatus.Queued, DownloadStatus.Downloading, DownloadStatus.Failed };
        for (int i = 0; i < remainingCount; i++)
        {
            var video = GenerateVideos(1)[0];
            video.Id = completeCount + i + 1;
            video.Status = otherStatuses[_random.Next(otherStatuses.Length)];
            video.DownloadedAt = null;
            video.FileSizeBytes = null;
            video.FilePath = null;
            videos.Add(video);
        }

        return videos;
    }

    private static string GenerateVideoId()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
        return new string(Enumerable.Range(0, 11)
            .Select(_ => chars[_random.Next(chars.Length)])
            .ToArray());
    }

    private static string GenerateTitle()
    {
        var prefix = _titlePrefixes[_random.Next(_titlePrefixes.Length)];
        var topic = _titleTopics[_random.Next(_titleTopics.Length)];
        var year = _random.Next(2020, 2026);

        return $"{prefix} {topic} ({year})";
    }

    private static string GenerateDescription()
    {
        var descriptions = new[]
        {
            "Learn the fundamentals and advanced techniques in this comprehensive tutorial.",
            "Everything you need to know to get started, explained in simple terms.",
            "Master the essential skills with this step-by-step guide.",
            "Discover the secrets and best practices from industry experts.",
            "A complete walkthrough covering all the important concepts and tools.",
            "Practical tips and tricks that you can apply right away.",
            "In-depth exploration of key topics with real-world examples.",
            "The ultimate resource for beginners and advanced users alike."
        };

        return descriptions[_random.Next(descriptions.Length)];
    }

    private static string SanitizeFilename(string filename)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Join("_", filename.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Generate a cross-platform video file path
    /// </summary>
    /// <param name="filename">The filename (without extension)</param>
    /// <returns>A platform-appropriate path (C:\Videos on Windows, /home/videos on Linux/Mac)</returns>
    private static string GenerateVideoPath(string filename)
    {
        var sanitizedFilename = SanitizeFilename(filename);
        var videoFileName = $"{sanitizedFilename}.mp4";

        // Use platform-appropriate base path
        if (OperatingSystem.IsWindows())
        {
            return Path.Combine("C:\\Videos", videoFileName);
        }
        else
        {
            // Linux/Mac - use /home/videos
            return Path.Combine("/home/videos", videoFileName);
        }
    }
}
