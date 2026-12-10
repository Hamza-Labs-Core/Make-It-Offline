using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Result of auditing the library for missing local files and uploader-removed/unavailable videos.
/// </summary>
public sealed record MissingVideoAuditResult(
    IReadOnlyList<int> MissingOnDiskIds,
    IReadOnlyList<int> UnavailableOnlineIds,
    IReadOnlyList<int> RestoredOnDiskIds,
    int CheckedLocalFiles)
{
    public int NewlyMarkedCount => MissingOnDiskIds.Count + UnavailableOnlineIds.Count;
}

/// <summary>
/// Detects videos that were removed/made private online by their uploader or whose downloaded file is missing on disk.
/// </summary>
public static class MissingVideoDetector
{
    public const string MissingOnDiskReason = "File not found on disk";
    public const string UnavailableOnlineReason = "Removed or unavailable online";

    private static readonly string[] UnavailableErrorNeedles =
    [
        "video unavailable",
        "private video",
        "this video has been removed",
        "this video is no longer available",
        "account associated with this video has been terminated",
        "deleted video",
        "this video is private",
        "video is not available",
        "removed by the uploader",
        "copyright claim",
        "blocked it in your country",
        "marked as missing in tartube",
        "blocked or unavailable in tartube"
    ];

    /// <summary>
    /// Returns true when <paramref name="errorMessage"/> indicates the video was removed, deleted, made private,
    /// or otherwise became unavailable from its source.
    /// </summary>
    public static bool IsUnavailableError(string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            return false;

        foreach (var needle in UnavailableErrorNeedles)
        {
            if (errorMessage.Contains(needle, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Audits a set of library videos in parallel to find:
    /// 1. Downloaded videos (not auto-deleted) whose <see cref="Video.FilePath"/> no longer exists on disk.
    /// 2. Failed videos whose <see cref="Video.ErrorMessage"/> indicates uploader removal / unavailability.
    /// 3. Videos previously marked missing on disk whose file has reappeared.
    /// </summary>
    public static MissingVideoAuditResult Audit(
        IEnumerable<Video> videos,
        Func<string, bool>? fileExists = null)
    {
        var checkExists = fileExists ?? File.Exists;
        var list = videos as IList<Video> ?? videos.ToList();

        var missingOnDisk = new ConcurrentBag<int>();
        var unavailableOnline = new ConcurrentBag<int>();
        var restoredOnDisk = new ConcurrentBag<int>();
        var checkedLocalFiles = 0;

        Parallel.ForEach(list, video =>
        {
            if (video.Status == DownloadStatus.Complete
                && video.FileRemovedAt == null
                && !string.IsNullOrWhiteSpace(video.FilePath))
            {
                System.Threading.Interlocked.Increment(ref checkedLocalFiles);
                bool exists;
                try
                {
                    exists = checkExists(video.FilePath);
                }
                catch
                {
                    exists = false;
                }

                if (!exists)
                {
                    if (!video.IsMissing)
                        missingOnDisk.Add(video.Id);
                }
                else if (video.IsMissing
                    && string.Equals(video.MissingReason, MissingOnDiskReason, StringComparison.OrdinalIgnoreCase))
                {
                    restoredOnDisk.Add(video.Id);
                }
            }
            else if (video.Status == DownloadStatus.Failed
                && !video.IsMissing
                && IsUnavailableError(video.ErrorMessage))
            {
                unavailableOnline.Add(video.Id);
            }
        });

        return new MissingVideoAuditResult(
            missingOnDisk.OrderBy(id => id).ToList(),
            unavailableOnline.OrderBy(id => id).ToList(),
            restoredOnDisk.OrderBy(id => id).ToList(),
            checkedLocalFiles);
    }
}
