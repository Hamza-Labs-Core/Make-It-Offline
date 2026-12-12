using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Extracts single JPEG preview frames from a local video file (default implementation uses FFmpeg).
/// </summary>
public interface IHoverPreviewFrameExtractor
{
    /// <summary>Returns true when the underlying frame extractor (e.g. FFmpeg) is available.</summary>
    bool IsAvailable(string? configuredFfmpegPath);

    /// <summary>
    /// Extracts a single preview JPEG frame at <paramref name="timestamp"/> into <paramref name="outputFilePath"/>.
    /// Returns true if a non-empty JPEG frame was written to disk.
    /// </summary>
    Task<bool> ExtractFrameAsync(
        string videoFilePath,
        TimeSpan timestamp,
        string outputFilePath,
        string? configuredFfmpegPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Optional fallback duration probe when <see cref="Video.Duration"/> is not populated in the database.
    /// </summary>
    Task<TimeSpan?> ProbeDurationAsync(
        string videoFilePath,
        string? configuredFfmpegPath,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Service for lightweight debounced thumbnail hover previews on downloaded local videos.
/// </summary>
public interface IHoverPreviewService
{
    bool IsEnabled { get; }
    string CacheRoot { get; }
    TimeSpan HoverDebounceDelay { get; }
    TimeSpan FrameCycleInterval { get; }

    /// <summary>
    /// Returns cached or freshly extracted preview JPEG frame paths for a local downloaded video.
    /// Gracefully returns an empty list when disabled, file is missing, or FFmpeg is unavailable.
    /// </summary>
    Task<IReadOnlyList<string>> GetOrCreatePreviewFramesAsync(Video video, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a debounced hover preview session: waits <see cref="HoverDebounceDelay"/>, loads or extracts frames,
    /// cycles through them every <see cref="FrameCycleInterval"/>, and invokes <paramref name="onFrameChanged"/>
    /// with <c>null</c> in <c>finally</c> to revert immediately to the normal thumbnail on pointer exit.
    /// </summary>
    Task RunHoverPreviewSessionAsync(
        Video video,
        Action<string?> onFrameChanged,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default FFmpeg-backed frame extractor for hover previews using fast keyframe seeking (<c>-ss</c> before <c>-i</c>)
/// and low-memory 320px wide JPEG output.
/// </summary>
public sealed class FfmpegHoverPreviewFrameExtractor : IHoverPreviewFrameExtractor
{
    private static readonly TimeSpan PerFrameTimeout = TimeSpan.FromSeconds(8);
    private readonly ISplitMediaTool _mediaTool;
    private readonly ILoggerService _logger;

    public FfmpegHoverPreviewFrameExtractor(ISplitMediaTool? mediaTool = null, ILoggerService? logger = null)
    {
        _logger = logger ?? LoggerService.ForContext<FfmpegHoverPreviewFrameExtractor>();
        _mediaTool = mediaTool ?? new FfmpegSplitMediaTool(_logger);
    }

    public bool IsAvailable(string? configuredFfmpegPath) =>
        _mediaTool.IsFFmpegAvailable(configuredFfmpegPath);

    public async Task<TimeSpan?> ProbeDurationAsync(
        string videoFilePath,
        string? configuredFfmpegPath,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(PerFrameTimeout);
        try
        {
            var summary = await _mediaTool.ProbeAsync(videoFilePath, configuredFfmpegPath, timeoutCts.Token).ConfigureAwait(false);
            return summary?.Duration is { } d && d > TimeSpan.Zero ? d : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Hover preview duration probe timed out after {TimeoutSeconds}s for {FilePath}",
                PerFrameTimeout.TotalSeconds, videoFilePath);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Hover preview duration probe failed for {FilePath}: {Error}", videoFilePath, ex.Message);
            return null;
        }
    }

    public async Task<bool> ExtractFrameAsync(
        string videoFilePath,
        TimeSpan timestamp,
        string outputFilePath,
        string? configuredFfmpegPath,
        CancellationToken cancellationToken = default)
    {
        var ffmpeg = _mediaTool.ResolveFFmpegExecutable(configuredFfmpegPath);
        if (ffmpeg == null)
            return false;

        var parentDir = Path.GetDirectoryName(outputFilePath);
        if (!string.IsNullOrEmpty(parentDir))
            Directory.CreateDirectory(parentDir);

        var seekSeconds = Math.Max(0, timestamp.TotalSeconds).ToString("0.###", CultureInfo.InvariantCulture);

        var psi = new ProcessStartInfo(ffmpeg)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        psi.ArgumentList.Add("-nostdin");
        psi.ArgumentList.Add("-hide_banner");
        psi.ArgumentList.Add("-loglevel");
        psi.ArgumentList.Add("error");
        psi.ArgumentList.Add("-y");
        psi.ArgumentList.Add("-ss");
        psi.ArgumentList.Add(seekSeconds);
        psi.ArgumentList.Add("-i");
        psi.ArgumentList.Add(videoFilePath);
        psi.ArgumentList.Add("-an");
        psi.ArgumentList.Add("-sn");
        psi.ArgumentList.Add("-dn");
        psi.ArgumentList.Add("-vframes");
        psi.ArgumentList.Add("1");
        psi.ArgumentList.Add("-vf");
        psi.ArgumentList.Add("scale=320:-2");
        psi.ArgumentList.Add("-q:v");
        psi.ArgumentList.Add("6");
        psi.ArgumentList.Add(outputFilePath);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(PerFrameTimeout);

        Task<string>? stderrTask = null;
        Task<string>? stdoutTask = null;
        try
        {
            using var process = Process.Start(psi);
            if (process == null)
                return false;

            using var reg = timeoutCts.Token.Register(() => TryKill(process));
            stderrTask = process.StandardError.ReadToEndAsync(timeoutCts.Token);
            stdoutTask = process.StandardOutput.ReadToEndAsync(timeoutCts.Token);
            await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
            _ = await stdoutTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);

            if (process.ExitCode != 0)
            {
                _logger.LogDebug("FFmpeg hover frame extraction failed (ExitCode={ExitCode}, Seek={Seek}s, File={File}): {Stderr}",
                    process.ExitCode, seekSeconds, videoFilePath, stderr.Trim());
                return false;
            }

            return File.Exists(outputFilePath) && new FileInfo(outputFilePath).Length > 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            ObserveTask(stdoutTask);
            ObserveTask(stderrTask);
            throw;
        }
        catch (OperationCanceledException)
        {
            ObserveTask(stdoutTask);
            ObserveTask(stderrTask);
            _logger.LogDebug("FFmpeg hover frame extraction timed out after {TimeoutSeconds}s for {File}",
                PerFrameTimeout.TotalSeconds, videoFilePath);
            return false;
        }
        catch (Exception ex)
        {
            ObserveTask(stdoutTask);
            ObserveTask(stderrTask);
            _logger.LogDebug("FFmpeg hover frame extraction error for {File}: {Error}", videoFilePath, ex.Message);
            return false;
        }
    }

    private static void ObserveTask(Task? task)
    {
        if (task == null)
            return;
        _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(1000);
            }
        }
        catch
        {
            // Process already exited
        }
    }
}

/// <summary>
/// Manages debounced video hover previews with disk-backed LRU frame caching under
/// <c>AppPaths.ThumbnailsDir/hover-cache/&lt;videoId&gt;</c>.
/// </summary>
public sealed class HoverPreviewService : IHoverPreviewService
{
    public const int DefaultFrameCount = 4;
    public const int DefaultMaxCacheEntries = 200;
    public const long DefaultMaxCacheBytes = 50L * 1024 * 1024; // 50 MB

    private const string LruMarkerFileName = ".lru";
    private const int VideoLockStripeCount = 32;

    private readonly AppSettings _settings;
    private readonly IHoverPreviewFrameExtractor _frameExtractor;
    private readonly ILoggerService _logger;
    private readonly int _maxCacheEntries;
    private readonly long _maxCacheBytes;
    private readonly SemaphoreSlim _extractionGate = new(2, 2);
    private readonly SemaphoreSlim[] _videoLockStripes = Enumerable.Range(0, VideoLockStripeCount).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    private readonly ConcurrentDictionary<string, int> _activeKeys = new(StringComparer.Ordinal);
    private readonly object _evictionLock = new();

    public HoverPreviewService(
        AppSettings settings,
        IHoverPreviewFrameExtractor? frameExtractor = null,
        ILoggerService? logger = null,
        string? cacheRoot = null,
        TimeSpan? hoverDebounceDelay = null,
        TimeSpan? frameCycleInterval = null,
        int maxCacheEntries = DefaultMaxCacheEntries,
        long maxCacheBytes = DefaultMaxCacheBytes)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? LoggerService.ForContext<HoverPreviewService>();
        _frameExtractor = frameExtractor ?? new FfmpegHoverPreviewFrameExtractor(logger: _logger);
        var rawCacheRoot = string.IsNullOrWhiteSpace(cacheRoot)
            ? Path.Combine(AppPaths.ThumbnailsDir, "hover-cache")
            : cacheRoot;
        CacheRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rawCacheRoot));
        HoverDebounceDelay = hoverDebounceDelay ?? TimeSpan.FromMilliseconds(350);
        FrameCycleInterval = frameCycleInterval ?? TimeSpan.FromMilliseconds(700);
        _maxCacheEntries = Math.Max(1, maxCacheEntries);
        _maxCacheBytes = Math.Max(1024, maxCacheBytes);

        _logger.LogInformation(
            "HoverPreviewService initialized: CacheRoot={CacheRoot}, DebounceMs={DebounceMs}, CycleMs={CycleMs}, MaxEntries={MaxEntries}, MaxBytes={MaxBytes}",
            CacheRoot, HoverDebounceDelay.TotalMilliseconds, FrameCycleInterval.TotalMilliseconds, _maxCacheEntries, _maxCacheBytes);
    }

    public bool IsEnabled => _settings.EnableHoverPreview;
    public string CacheRoot { get; }
    public TimeSpan HoverDebounceDelay { get; }
    public TimeSpan FrameCycleInterval { get; }

    /// <summary>
    /// Computes evenly spaced preview timestamps (default 20%, 40%, 60%, 80% for 4 frames).
    /// Falls back to small fixed offsets when duration is unknown, or <see cref="TimeSpan.Zero"/> for very short clips.
    /// </summary>
    public static IReadOnlyList<TimeSpan> CalculatePreviewTimestamps(TimeSpan? duration, int frameCount = DefaultFrameCount)
    {
        var count = Math.Clamp(frameCount, 1, 8);

        if (duration is not { } validDuration || validDuration <= TimeSpan.Zero)
        {
            var fallback = new List<TimeSpan>(count);
            for (int i = 0; i < count; i++)
            {
                fallback.Add(TimeSpan.FromSeconds(2 + (i * 4)));
            }
            return fallback;
        }

        if (validDuration < TimeSpan.FromMilliseconds(500))
        {
            return [TimeSpan.Zero];
        }

        var result = new List<TimeSpan>(count);
        for (int i = 0; i < count; i++)
        {
            var fraction = (i + 1.0) / (count + 1.0);
            result.Add(TimeSpan.FromSeconds(validDuration.TotalSeconds * fraction));
        }

        return result;
    }

    public async Task<IReadOnlyList<string>> GetOrCreatePreviewFramesAsync(Video video, CancellationToken cancellationToken = default)
    {
        if (video == null || !IsEnabled)
            return [];

        var resolvedPath = VideoPlayerService.ResolveVideoFilePath(video.FilePath, _settings.DownloadFolder);
        if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
            return [];

        cancellationToken.ThrowIfCancellationRequested();

        var cacheKey = GetCacheKey(video, resolvedPath);
        var videoCacheDir = Path.Combine(CacheRoot, cacheKey);

        AcquireActiveKey(cacheKey);
        try
        {
            // Fast path: reuse existing cached frames without acquiring FFmpeg semaphore
            var cachedFrames = TryGetCachedFrames(videoCacheDir);
            if (cachedFrames.Count > 0)
            {
                TouchCacheDirectory(videoCacheDir);
                _logger.LogDebug("Hover preview cache hit: VideoId={VideoId}, CacheKey={CacheKey}, Frames={FrameCount}",
                    video.Id, cacheKey, cachedFrames.Count);
                return cachedFrames;
            }

            if (!_frameExtractor.IsAvailable(_settings.FFmpegPath))
            {
                _logger.LogDebug("Hover preview skipped: FFmpeg not available at {FFmpegPath}", _settings.FFmpegPath);
                return [];
            }

            var videoLock = GetVideoLock(cacheKey);
            await videoLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                // Double-check cache after acquiring per-video lock
                cachedFrames = TryGetCachedFrames(videoCacheDir);
                if (cachedFrames.Count > 0)
                {
                    TouchCacheDirectory(videoCacheDir);
                    return cachedFrames;
                }

                await _extractionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    return await ExtractAndCacheFramesCoreAsync(video, resolvedPath, cacheKey, videoCacheDir, cancellationToken)
                        .ConfigureAwait(false);
                }
                finally
                {
                    _extractionGate.Release();
                }
            }
            finally
            {
                videoLock.Release();
            }
        }
        finally
        {
            ReleaseActiveKey(cacheKey);
        }
    }

    public async Task RunHoverPreviewSessionAsync(
        Video video,
        Action<string?> onFrameChanged,
        CancellationToken cancellationToken = default)
    {
        if (video == null || onFrameChanged == null || !IsEnabled || string.IsNullOrWhiteSpace(video.FilePath))
            return;

        var emittedAnyFrame = false;
        string? activeKey = null;
        try
        {
            // Debounce FIRST so fast scrolling/mouse sweeps never touch slow/sleeping HDDs or trigger FFmpeg work
            if (HoverDebounceDelay > TimeSpan.Zero)
            {
                await Task.Delay(HoverDebounceDelay, cancellationToken).ConfigureAwait(false);
            }

            if (cancellationToken.IsCancellationRequested || !IsEnabled)
                return;

            var resolvedPath = VideoPlayerService.ResolveVideoFilePath(video.FilePath, _settings.DownloadFolder);
            if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
                return;

            activeKey = GetCacheKey(video, resolvedPath);
            AcquireActiveKey(activeKey);

            var frames = await GetOrCreatePreviewFramesAsync(video, cancellationToken).ConfigureAwait(false);
            if (frames.Count == 0 || cancellationToken.IsCancellationRequested || !IsEnabled)
                return;

            var index = 0;
            while (!cancellationToken.IsCancellationRequested && IsEnabled)
            {
                emittedAnyFrame = true;
                onFrameChanged(frames[index]);
                if (cancellationToken.IsCancellationRequested)
                    break;

                if (frames.Count == 1)
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
                    break;
                }

                index = (index + 1) % frames.Count;
                await Task.Delay(FrameCycleInterval, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected immediately when pointer exits or row recycles
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Hover preview session ended with error for VideoId={VideoId}: {Error}", video.Id, ex.Message);
        }
        finally
        {
            if (activeKey != null)
            {
                ReleaseActiveKey(activeKey);
            }

            if (emittedAnyFrame)
            {
                try
                {
                    onFrameChanged(null);
                }
                catch
                {
                    // Never throw during hover teardown
                }
            }
        }
    }

    private async Task<IReadOnlyList<string>> ExtractAndCacheFramesCoreAsync(
        Video video,
        string resolvedPath,
        string cacheKey,
        string videoCacheDir,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        var duration = video.Duration;
        if (duration is not { } d || d <= TimeSpan.Zero)
        {
            duration = await _frameExtractor.ProbeDurationAsync(resolvedPath, _settings.FFmpegPath, cancellationToken)
                .ConfigureAwait(false);
        }

        var timestamps = CalculatePreviewTimestamps(duration, DefaultFrameCount);
        Directory.CreateDirectory(videoCacheDir);

        var tempFiles = new List<(string TempPath, string FinalPath)>(timestamps.Count);
        try
        {
            for (int i = 0; i < timestamps.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var finalPath = Path.Combine(videoCacheDir, $"frame_{i}.jpg");
                var tempPath = Path.Combine(videoCacheDir, $"frame_{i}.{Guid.NewGuid():N}.tmp.jpg");

                var ok = await _frameExtractor.ExtractFrameAsync(
                    resolvedPath,
                    timestamps[i],
                    tempPath,
                    _settings.FFmpegPath,
                    cancellationToken).ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();

                if (ok && File.Exists(tempPath) && new FileInfo(tempPath).Length > 0)
                {
                    tempFiles.Add((tempPath, finalPath));
                }
                else
                {
                    TryDeleteFile(tempPath);
                }
            }

            if (tempFiles.Count == 0)
            {
                TryDeleteDirectory(videoCacheDir);
                return [];
            }

            var finalPaths = new List<string>(tempFiles.Count);
            foreach (var (tempPath, finalPath) in tempFiles)
            {
                File.Move(tempPath, finalPath, overwrite: true);
                finalPaths.Add(finalPath);
            }

            TouchCacheDirectory(videoCacheDir);
            EnforceCacheBudget(protectedKey: cacheKey);

            sw.Stop();
            _logger.LogInformation(
                "Hover preview frames extracted: VideoId={VideoId}, CacheKey={CacheKey}, Frames={FrameCount}, ElapsedMs={ElapsedMs}",
                video.Id, cacheKey, finalPaths.Count, sw.ElapsedMilliseconds);

            return finalPaths;
        }
        catch (OperationCanceledException)
        {
            foreach (var (tempPath, _) in tempFiles)
                TryDeleteFile(tempPath);

            // Clean up any leftover temp files and empty cache dir on cancellation
            CleanupTempFiles(videoCacheDir);
            throw;
        }
        catch (Exception ex)
        {
            foreach (var (tempPath, _) in tempFiles)
                TryDeleteFile(tempPath);
            CleanupTempFiles(videoCacheDir);
            _logger.LogWarning("Failed to extract hover preview frames for VideoId={VideoId}: {Error}", video.Id, ex.Message);
            return [];
        }
    }

    private static string GetCacheKey(Video video, string resolvedPath)
    {
        if (video.Id > 0)
            return video.Id.ToString(CultureInfo.InvariantCulture);

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(resolvedPath.ToLowerInvariant()));
        return Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }

    private static IReadOnlyList<string> TryGetCachedFrames(string videoCacheDir)
    {
        if (!Directory.Exists(videoCacheDir))
            return [];

        try
        {
            var files = Directory.GetFiles(videoCacheDir, "frame_*.jpg")
                .Where(f => !f.EndsWith(".tmp.jpg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList();

            if (files.Count == 0)
                return [];

            var valid = new List<string>(files.Count);
            foreach (var file in files)
            {
                var info = new FileInfo(file);
                if (info.Exists && info.Length > 0)
                    valid.Add(file);
            }

            return valid;
        }
        catch
        {
            return [];
        }
    }

    private static void TouchCacheDirectory(string videoCacheDir)
    {
        try
        {
            var now = DateTime.UtcNow;
            var marker = Path.Combine(videoCacheDir, LruMarkerFileName);
            File.WriteAllText(marker, now.Ticks.ToString(CultureInfo.InvariantCulture));
            File.SetLastWriteTimeUtc(marker, now);
            Directory.SetLastWriteTimeUtc(videoCacheDir, now);
        }
        catch
        {
            // Best-effort LRU touch
        }
    }

    private void EnforceCacheBudget(string protectedKey)
    {
        lock (_evictionLock)
        {
            if (!Directory.Exists(CacheRoot))
                return;

            try
            {
                var entries = new List<(string DirPath, string Key, DateTime LastUsedUtc, long SizeBytes)>();
                long totalBytes = 0;

                foreach (var dir in Directory.GetDirectories(CacheRoot))
                {
                    var key = Path.GetFileName(dir);
                    var size = ComputeDirectoryBytes(dir);
                    var lastUsed = ReadLastUsedUtc(dir);
                    entries.Add((dir, key, lastUsed, size));
                    totalBytes += size;
                }

                if (entries.Count <= _maxCacheEntries && totalBytes <= _maxCacheBytes)
                    return;

                var evictCandidates = entries
                    .Where(e => !string.Equals(e.Key, protectedKey, StringComparison.Ordinal) && !IsKeyActive(e.Key))
                    .OrderBy(e => e.LastUsedUtc)
                    .ToList();

                var remainingCount = entries.Count;
                var evictedCount = 0;
                long reclaimedBytes = 0;

                foreach (var candidate in evictCandidates)
                {
                    if (remainingCount <= _maxCacheEntries && totalBytes <= _maxCacheBytes)
                        break;

                    if (TryDeleteDirectory(candidate.DirPath))
                    {
                        remainingCount--;
                        totalBytes -= candidate.SizeBytes;
                        evictedCount++;
                        reclaimedBytes += candidate.SizeBytes;
                    }
                }

                if (evictedCount > 0)
                {
                    _logger.LogInformation(
                        "Hover preview cache LRU eviction: EvictedEntries={Evicted}, ReclaimedBytes={ReclaimedBytes}, RemainingEntries={Remaining}, RemainingBytes={RemainingBytes}",
                        evictedCount, reclaimedBytes, remainingCount, totalBytes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Hover preview cache eviction failed: {Error}", ex.Message);
            }
        }
    }

    private static DateTime ReadLastUsedUtc(string dir)
    {
        try
        {
            var marker = Path.Combine(dir, LruMarkerFileName);
            if (File.Exists(marker))
            {
                var text = File.ReadAllText(marker).Trim();
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks))
                    return new DateTime(ticks, DateTimeKind.Utc);
                return File.GetLastWriteTimeUtc(marker);
            }
            return Directory.GetLastWriteTimeUtc(dir);
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    private static long ComputeDirectoryBytes(string dir)
    {
        long total = 0;
        try
        {
            foreach (var file in Directory.GetFiles(dir))
            {
                try { total += new FileInfo(file).Length; } catch { }
            }
        }
        catch
        {
            // Ignore transient IO errors
        }
        return total;
    }

    private SemaphoreSlim GetVideoLock(string cacheKey)
    {
        var hash = StringComparer.Ordinal.GetHashCode(cacheKey);
        return _videoLockStripes[(int)((uint)hash % (uint)_videoLockStripes.Length)];
    }

    private void AcquireActiveKey(string key) =>
        _activeKeys.AddOrUpdate(key, 1, (_, count) => count + 1);

    private void ReleaseActiveKey(string key)
    {
        while (_activeKeys.TryGetValue(key, out var current))
        {
            if (current <= 1)
            {
                if (_activeKeys.TryRemove(new KeyValuePair<string, int>(key, current)))
                    return;
            }
            else if (_activeKeys.TryUpdate(key, current - 1, current))
            {
                return;
            }
        }
    }

    private bool IsKeyActive(string key) =>
        _activeKeys.TryGetValue(key, out var count) && count > 0;

    private void CleanupTempFiles(string videoCacheDir)
    {
        try
        {
            if (!Directory.Exists(videoCacheDir))
                return;

            foreach (var tmp in Directory.GetFiles(videoCacheDir, "*.tmp.jpg"))
                TryDeleteFile(tmp);

            if (Directory.GetFiles(videoCacheDir).Length == 0)
                TryDeleteDirectory(videoCacheDir);
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Best-effort cleanup
        }
    }

    private bool TryDeleteDirectory(string path)
    {
        try
        {
            var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            var parent = Path.GetDirectoryName(fullPath);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (string.IsNullOrEmpty(parent) || !string.Equals(parent, CacheRoot, comparison))
            {
                _logger.LogWarning("Refused to delete hover cache directory outside CacheRoot: {Path}", fullPath);
                return false;
            }

            if (!Directory.Exists(fullPath))
                return true;

            if ((File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != 0)
            {
                _logger.LogWarning("Refused to recursively delete reparse point inside hover cache: {Path}", fullPath);
                return false;
            }

            Directory.Delete(fullPath, recursive: true);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
