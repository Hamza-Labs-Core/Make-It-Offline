using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Models.Data;
using YoutubeDLSharp.Metadata;

namespace MakeItOffline.Avalonia.Services;

/// <summary>Result of caching a channel's local avatar and banner images.</summary>
public sealed record ChannelMediaCacheResult(string? AvatarFilePath, string? BannerFilePath);

/// <summary>
/// Downloads and caches channel avatars and banners locally into the application's channel thumbnails folder,
/// respecting VPN routing, filename safety, payload size limits, and offline fallback.
/// </summary>
public interface IChannelAvatarService
{
    Task<string?> CacheAvatarAsync(Channel channel, string? avatarUrl = null, bool forceRefresh = false, CancellationToken cancellationToken = default);
    Task<string?> CacheBannerAsync(Channel channel, string? bannerUrl = null, bool forceRefresh = false, CancellationToken cancellationToken = default);
    Task<ChannelMediaCacheResult> CacheChannelMediaAsync(Channel channel, string? avatarUrl = null, string? bannerUrl = null, bool forceRefresh = false, CancellationToken cancellationToken = default);
}

public sealed class ChannelAvatarService : IChannelAvatarService
{
    public const long DefaultMaxAvatarBytes = 5L * 1024 * 1024;  // 5 MB
    public const long DefaultMaxBannerBytes = 10L * 1024 * 1024; // 10 MB

    private readonly HttpClient _httpClient;
    private readonly string? _cacheDirectoryOverride;
    private readonly long _maxAvatarBytes;
    private readonly long _maxBannerBytes;
    private readonly ILoggerService _logger;

    private string CacheDirectory => string.IsNullOrWhiteSpace(_cacheDirectoryOverride)
        ? AppPaths.ChannelThumbnailsFolder
        : _cacheDirectoryOverride;

    public ChannelAvatarService(
        HttpClient? httpClient = null,
        string? cacheDirectory = null,
        long maxAvatarBytes = DefaultMaxAvatarBytes,
        long maxBannerBytes = DefaultMaxBannerBytes,
        ILoggerService? logger = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        _cacheDirectoryOverride = cacheDirectory;
        _maxAvatarBytes = maxAvatarBytes > 0 ? maxAvatarBytes : DefaultMaxAvatarBytes;
        _maxBannerBytes = maxBannerBytes > 0 ? maxBannerBytes : DefaultMaxBannerBytes;
        _logger = logger ?? LoggerService.ForContext<ChannelAvatarService>();
    }

    public Task<string?> CacheAvatarAsync(
        Channel channel,
        string? avatarUrl = null,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(avatarUrl) ? channel.ThumbnailUrl : avatarUrl;
        return DownloadMediaAsync(channel, url, channel.ThumbnailFilePath, "avatar", _maxAvatarBytes, forceRefresh, cancellationToken);
    }

    public Task<string?> CacheBannerAsync(
        Channel channel,
        string? bannerUrl = null,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(bannerUrl) ? channel.BannerUrl : bannerUrl;
        return DownloadMediaAsync(channel, url, channel.BannerFilePath, "banner", _maxBannerBytes, forceRefresh, cancellationToken);
    }

    public async Task<ChannelMediaCacheResult> CacheChannelMediaAsync(
        Channel channel,
        string? avatarUrl = null,
        string? bannerUrl = null,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        var avatar = await CacheAvatarAsync(channel, avatarUrl, forceRefresh, cancellationToken).ConfigureAwait(false);
        var banner = await CacheBannerAsync(channel, bannerUrl, forceRefresh, cancellationToken).ConfigureAwait(false);
        return new ChannelMediaCacheResult(avatar, banner);
    }

    /// <summary>
    /// Extracts the channel avatar URL from yt-dlp metadata: prefers uncropped avatar, then largest square thumbnail.
    /// </summary>
    public static string? ExtractAvatarUrl(VideoData data)
    {
        if (IsHttpUrl(data.Thumbnail))
            return data.Thumbnail;

        var thumbnails = data.Thumbnails ?? [];
        return thumbnails.FirstOrDefault(t =>
                   string.Equals(t.ID, "avatar_uncropped", StringComparison.OrdinalIgnoreCase) && IsHttpUrl(t.Url))?.Url
               ?? thumbnails.FirstOrDefault(t =>
                   t.ID != null && t.ID.Contains("avatar", StringComparison.OrdinalIgnoreCase) && IsHttpUrl(t.Url))?.Url
               ?? thumbnails.Where(t => t.Width is > 0 && t.Width == t.Height && IsHttpUrl(t.Url))
                   .OrderByDescending(t => t.Width)
                   .FirstOrDefault()?.Url;
    }

    /// <summary>
    /// Extracts the channel banner URL from yt-dlp metadata: prefers uncropped banner, then any banner ID, then widest wide image.
    /// </summary>
    public static string? ExtractBannerUrl(VideoData data)
    {
        var thumbnails = data.Thumbnails ?? [];
        return thumbnails.FirstOrDefault(t =>
                   string.Equals(t.ID, "banner_uncropped", StringComparison.OrdinalIgnoreCase) && IsHttpUrl(t.Url))?.Url
               ?? thumbnails.Where(t =>
                       t.ID != null && t.ID.Contains("banner", StringComparison.OrdinalIgnoreCase) && IsHttpUrl(t.Url))
                   .OrderByDescending(t => t.Width ?? 0)
                   .FirstOrDefault()?.Url
               ?? thumbnails.Where(t => t.Width is > 0 && t.Height is > 0 && t.Width >= t.Height * 2 && IsHttpUrl(t.Url))
                   .OrderByDescending(t => t.Width)
                   .FirstOrDefault()?.Url;
    }

    /// <summary>Produces a safe, traversal-free filename prefix from a channel identifier.</summary>
    public static string SanitizeIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "channel";

        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (ch is '/' or '\\' or '.' or ':' or '*' or '?' or '"' or '<' or '>' or '|' || Array.IndexOf(invalid, ch) >= 0)
                sb.Append('_');
            else if (char.IsLetterOrDigit(ch) || ch is '-' or '_')
                sb.Append(ch);
            else
                sb.Append('_');
        }

        var cleaned = sb.ToString().Trim('_');
        while (cleaned.Contains("__", StringComparison.Ordinal))
            cleaned = cleaned.Replace("__", "_", StringComparison.Ordinal);

        if (string.IsNullOrWhiteSpace(cleaned))
            return "channel";

        return cleaned.Length > 80 ? cleaned[..80] : cleaned;
    }

    private async Task<string?> DownloadMediaAsync(
        Channel channel,
        string? url,
        string? existingLocalPath,
        string kind,
        long maxBytes,
        bool forceRefresh,
        CancellationToken cancellationToken)
    {
        // Respect VPN route: never leak direct HTTP requests for channels routed through a named VPN gateway.
        if (!string.IsNullOrWhiteSpace(channel.VpnRoute) && !VpnRoutes.IsDirect(channel.VpnRoute))
        {
            _logger.LogDebug("Skipping direct {Kind} download for channel {ChannelId} ({Name}) due to VPN route {Route}",
                kind, channel.Id, channel.Name, channel.VpnRoute);
            return HasValidFile(existingLocalPath) ? existingLocalPath : null;
        }

        if (!forceRefresh && HasValidFile(existingLocalPath))
            return existingLocalPath;

        if (!IsHttpUrl(url))
            return HasValidFile(existingLocalPath) ? existingLocalPath : null;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to download channel {Kind} for {ChannelId}: Status={Status}, Url={Url}",
                    kind, channel.Id, response.StatusCode, url);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (!IsAllowedImageContentType(contentType))
            {
                _logger.LogWarning("Rejected non-image channel {Kind} for {ChannelId}: ContentType={ContentType}, Url={Url}",
                    kind, channel.Id, contentType ?? "(none)", url);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            if (response.Content.Headers.ContentLength is long declaredLength && declaredLength > maxBytes)
            {
                _logger.LogWarning("Rejected oversized channel {Kind} for {ChannelId}: DeclaredBytes={Bytes}, Limit={Limit}",
                    kind, channel.Id, declaredLength, maxBytes);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            var bytes = await ReadWithLimitAsync(response.Content, maxBytes, cancellationToken).ConfigureAwait(false);
            if (bytes == null || bytes.Length == 0)
            {
                _logger.LogWarning("Rejected empty or oversized channel {Kind} stream for {ChannelId}: Limit={Limit}",
                    kind, channel.Id, maxBytes);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            var directory = CacheDirectory;
            Directory.CreateDirectory(directory);

            var key = SanitizeIdentifier(!string.IsNullOrWhiteSpace(channel.ChannelId)
                ? channel.ChannelId
                : channel.Id > 0 ? $"id-{channel.Id}" : channel.Name);
            var extension = ResolveExtension(contentType, url!);
            var fileName = $"channel-{key}-{kind}{extension}";
            var finalPath = Path.GetFullPath(Path.Combine(directory, fileName));
            var rootPath = Path.GetFullPath(directory);

            if (!finalPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Refused unsafe channel {Kind} target path: {Path}", kind, finalPath);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            var tempPath = finalPath + $".tmp-{Guid.NewGuid():N}";
            try
            {
                await File.WriteAllBytesAsync(tempPath, bytes, cancellationToken).ConfigureAwait(false);
                File.Move(tempPath, finalPath, overwrite: true);
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }

            Behaviors.LocalImage.Invalidate(finalPath);
            if (!string.Equals(existingLocalPath, finalPath, StringComparison.OrdinalIgnoreCase))
                Behaviors.LocalImage.Invalidate(existingLocalPath);

            _logger.LogInformation("Cached channel {Kind}: ChannelId={ChannelId}, Path={Path}, Bytes={Bytes}",
                kind, channel.Id, finalPath, bytes.Length);
            return finalPath;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return HasValidFile(existingLocalPath) ? existingLocalPath : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning("Offline or failed caching channel {Kind} for {ChannelId}: {Error}",
                kind, channel.Id, ex.Message);
            return HasValidFile(existingLocalPath) ? existingLocalPath : null;
        }
    }

    private static async Task<byte[]?> ReadWithLimitAsync(HttpContent content, long maxBytes, CancellationToken ct)
    {
        await using var stream = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var memory = new MemoryStream();
        var buffer = new byte[16384];
        long total = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0)
                break;

            total += read;
            if (total > maxBytes)
                return null;

            memory.Write(buffer, 0, read);
        }

        return memory.ToArray();
    }

    private static bool IsHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool IsAllowedImageContentType(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType))
            return true;

        return mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveExtension(string? mediaType, string url)
    {
        if (!string.IsNullOrWhiteSpace(mediaType))
        {
            if (mediaType.Contains("webp", StringComparison.OrdinalIgnoreCase)) return ".webp";
            if (mediaType.Contains("png", StringComparison.OrdinalIgnoreCase)) return ".png";
            if (mediaType.Contains("gif", StringComparison.OrdinalIgnoreCase)) return ".gif";
            if (mediaType.Contains("jpeg", StringComparison.OrdinalIgnoreCase) || mediaType.Contains("jpg", StringComparison.OrdinalIgnoreCase)) return ".jpg";
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            var ext = Path.GetExtension(uri.AbsolutePath);
            if (ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif")
                return ext == ".jpeg" ? ".jpg" : ext;
        }

        return ".jpg";
    }

    private static bool HasValidFile(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Ignore temp cleanup failures
        }
    }
}
