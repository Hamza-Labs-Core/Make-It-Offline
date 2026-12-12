using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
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

public sealed class ChannelAvatarService : IChannelAvatarService, IDisposable
{
    public const long DefaultMaxAvatarBytes = 5L * 1024 * 1024;  // 5 MB
    public const long DefaultMaxBannerBytes = 10L * 1024 * 1024; // 10 MB
    private const int MaxRedirects = 3;

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly string? _cacheDirectoryOverride;
    private readonly long _maxAvatarBytes;
    private readonly long _maxBannerBytes;
    private readonly Func<string?>? _getVpnGateways;
    private readonly ILoggerService _logger;

    private string CacheDirectory => string.IsNullOrWhiteSpace(_cacheDirectoryOverride)
        ? AppPaths.ChannelThumbnailsFolder
        : _cacheDirectoryOverride;

    public ChannelAvatarService(
        HttpClient? httpClient = null,
        string? cacheDirectory = null,
        long maxAvatarBytes = DefaultMaxAvatarBytes,
        long maxBannerBytes = DefaultMaxBannerBytes,
        ILoggerService? logger = null,
        Func<string?>? getVpnGateways = null)
    {
        _ownsHttpClient = httpClient == null;
        _httpClient = httpClient ?? CreateSafeHttpClient();
        _cacheDirectoryOverride = cacheDirectory;
        _maxAvatarBytes = maxAvatarBytes > 0 ? maxAvatarBytes : DefaultMaxAvatarBytes;
        _maxBannerBytes = maxBannerBytes > 0 ? maxBannerBytes : DefaultMaxBannerBytes;
        _getVpnGateways = getVpnGateways;
        _logger = logger ?? LoggerService.ForContext<ChannelAvatarService>();
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
            _httpClient.Dispose();
    }

    private static HttpClient CreateSafeHttpClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(15)
        };
        return new HttpClient(handler, disposeHandler: true) { Timeout = TimeSpan.FromSeconds(20) };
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

    private static bool IsHttpUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url) &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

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
        // Respect VPN route: never leak direct HTTP requests for channels routed through a named or automatic VPN gateway.
        if (VpnRoutes.UsesVpn(channel.VpnRoute, _getVpnGateways?.Invoke()))
        {
            _logger.LogDebug("Skipping direct {Kind} download for channel {ChannelId} ({Name}) due to VPN route {Route}",
                kind, channel.Id, channel.Name, channel.VpnRoute ?? VpnRoutes.Default);
            return HasValidFile(existingLocalPath) ? existingLocalPath : null;
        }

        if (!forceRefresh && HasValidFile(existingLocalPath))
            return existingLocalPath;

        if (!IsSafePublicHttpUrl(url))
        {
            if (!string.IsNullOrWhiteSpace(url))
                _logger.LogWarning("Rejected unsafe channel {Kind} URL for {ChannelId}: {Url}", kind, channel.Id, url);
            return HasValidFile(existingLocalPath) ? existingLocalPath : null;
        }

        try
        {
            using var response = await SendWithSafeRedirectsAsync(url!, cancellationToken).ConfigureAwait(false);
            if (response == null)
            {
                _logger.LogWarning("Rejected unsafe redirect while downloading channel {Kind} for {ChannelId}: Url={Url}",
                    kind, channel.Id, url ?? string.Empty);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to download channel {Kind} for {ChannelId}: Status={Status}, Url={Url}",
                    kind, channel.Id, response.StatusCode, url ?? string.Empty);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (!IsAllowedImageContentType(contentType))
            {
                _logger.LogWarning("Rejected non-image channel {Kind} for {ChannelId}: ContentType={ContentType}, Url={Url}",
                    kind, channel.Id, contentType ?? "(none)", url ?? string.Empty);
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

            if (!TryDetectRasterExtension(bytes, out var magicExtension))
            {
                _logger.LogWarning("Rejected non-raster channel {Kind} payload for {ChannelId}: Bytes={Bytes}",
                    kind, channel.Id, bytes.Length);
                return HasValidFile(existingLocalPath) ? existingLocalPath : null;
            }

            var directory = CacheDirectory;
            Directory.CreateDirectory(directory);

            var key = SanitizeIdentifier(!string.IsNullOrWhiteSpace(channel.ChannelId)
                ? channel.ChannelId
                : channel.Id > 0 ? $"id-{channel.Id}" : channel.Name);
            var extension = magicExtension ?? ResolveExtension(contentType, url!);
            var fileName = $"channel-{key}-{kind}{extension}";
            var finalPath = Path.GetFullPath(Path.Combine(directory, fileName));
            var rootPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)) + Path.DirectorySeparatorChar;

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

    private async Task<HttpResponseMessage?> SendWithSafeRedirectsAsync(string url, CancellationToken ct)
    {
        var current = new Uri(url, UriKind.Absolute);
        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!IsSafePublicHttpUrl(current.AbsoluteUri))
                return null;

            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            var code = (int)response.StatusCode;
            if (code is >= 300 and < 400 && response.Headers.Location is { } location)
            {
                var next = location.IsAbsoluteUri ? location : new Uri(current, location);
                response.Dispose();
                if (!IsSafePublicHttpUrl(next.AbsoluteUri))
                    return null;
                current = next;
                continue;
            }

            return response;
        }

        return null;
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

    internal static bool IsSafePublicHttpUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return false;
        if (!string.IsNullOrEmpty(uri.UserInfo) || string.IsNullOrWhiteSpace(uri.Host))
            return false;

        var host = uri.Host;
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (IPAddress.TryParse(host, out var ip) && IsPrivateOrLoopback(ip))
            return false;

        return true;
    }

    private static bool IsPrivateOrLoopback(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.IPv6None))
            return true;

        var bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] == 10
                || bytes[0] == 127
                || (bytes[0] == 169 && bytes[1] == 254)
                || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                || (bytes[0] == 192 && bytes[1] == 168)
                || bytes[0] == 0
                || bytes[0] >= 224;
        }

        return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || (bytes[0] & 0xFE) == 0xFC;
    }

    private static bool IsAllowedImageContentType(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType))
            return true;

        if (mediaType.Contains("svg", StringComparison.OrdinalIgnoreCase))
            return false;

        return mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryDetectRasterExtension(byte[] bytes, out string? extension)
    {
        extension = null;
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            extension = ".jpg";
            return true;
        }
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            extension = ".png";
            return true;
        }
        if (bytes.Length >= 6 && bytes[0] == (byte)'G' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'8')
        {
            extension = ".gif";
            return true;
        }
        if (bytes.Length >= 12
            && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F'
            && bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P')
        {
            extension = ".webp";
            return true;
        }
        return false;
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
            var ext = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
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
