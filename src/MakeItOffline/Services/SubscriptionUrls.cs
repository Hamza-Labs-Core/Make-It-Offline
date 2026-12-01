using System;
using System.Text.RegularExpressions;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// What a subscription address is: a channel or a playlist, its ID, and the form two addresses are compared in.
/// Used by + Add and by subscription imports, so both decide the same way.
/// </summary>
public static partial class SubscriptionUrls
{
    private const string ChannelBase = "https://www.youtube.com/channel/";

    /// <summary>A playlist address: <c>/playlist?list=</c>, or a video address inside a playlist (<c>watch?v=…&amp;list=</c>).</summary>
    public static bool IsPlaylistUrl(string url) =>
        url.Contains("/playlist?list=") || url.Contains("/watch?v=") && url.Contains("&list=");

    /// <summary>An absolute http or https address.</summary>
    public static bool IsWebAddress(string? url) =>
        Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>The <c>UC…</c> ID in a YouTube channel or channel feed address, or null.</summary>
    public static string? ChannelIdOf(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.Contains("youtube.com", StringComparison.OrdinalIgnoreCase))
            return null;
        var match = ChannelIdInUrl().Match(url);
        return match.Success ? match.Groups["id"].Value : null;
    }

    /// <summary>The value of the <c>list=</c> parameter, or null.</summary>
    public static string? PlaylistIdOf(string? url)
    {
        var match = ListParameter().Match(url ?? string.Empty);
        return match.Success ? match.Groups["id"].Value : null;
    }

    /// <summary>Whether the text is a YouTube channel ID (<c>UC</c> and 22 more characters).</summary>
    public static bool IsChannelId(string? text) => text != null && ChannelId().IsMatch(text);

    /// <summary>The canonical address of a channel ID.</summary>
    public static string ChannelUrl(string channelId) => ChannelBase + channelId;

    /// <summary>
    /// A YouTube <c>/channel/UC…</c> address in its canonical form (https, www, no tab or trailing slash);
    /// any other address trimmed and otherwise unchanged.
    /// </summary>
    public static string NormalizeChannelUrl(string url)
    {
        var trimmed = url.Trim();
        var match = ChannelPath().Match(trimmed);
        return match.Success ? ChannelUrl(match.Groups["id"].Value) : trimmed;
    }

    /// <summary>
    /// The form two addresses are compared in: no scheme, no <c>www.</c>, no trailing slash, lower case.
    /// </summary>
    public static string Key(string url)
    {
        var key = url.Trim().ToLowerInvariant();
        var scheme = key.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
            key = key[(scheme + 3)..];
        if (key.StartsWith("www.", StringComparison.Ordinal))
            key = key[4..];
        return key.TrimEnd('/');
    }

    [GeneratedRegex(@"(?:/channel/|[?&]channel_id=)(?<id>UC[\w-]{22})(?![\w-])")]
    private static partial Regex ChannelIdInUrl();

    [GeneratedRegex(@"^https?://(?:www\.|m\.)?youtube\.com/channel/(?<id>UC[\w-]{22})(?:[/?#].*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ChannelPath();

    [GeneratedRegex(@"[?&]list=(?<id>[\w-]+)")]
    private static partial Regex ListParameter();

    [GeneratedRegex(@"^UC[\w-]{22}$")]
    private static partial Regex ChannelId();
}
