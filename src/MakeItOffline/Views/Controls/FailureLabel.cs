using System;
using Avalonia;
using Avalonia.Controls;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Views.Controls;

public sealed class FailureLabel : TextBlock
{
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<FailureLabel, string?>(nameof(Message));

    public static readonly StyledProperty<string?> SourceUrlProperty =
        AvaloniaProperty.Register<FailureLabel, string?>(nameof(SourceUrl));

    public FailureLabel() => IsVisible = false;

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public string? SourceUrl
    {
        get => GetValue(SourceUrlProperty);
        set => SetValue(SourceUrlProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != MessageProperty && change.Property != SourceUrlProperty)
            return;

        var message = Message;
        IsVisible = !string.IsNullOrWhiteSpace(message);
        if (!IsVisible)
            return;

        var error = DownloadService.ParseYtDlpError(
            message!.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries), SourceUrl);
        var (label, category) = error switch
        {
            YtDlpErrorType.ChannelUnavailable => ("Channel unavailable", "Unavailable"),
            YtDlpErrorType.PlaylistUnavailable => ("Playlist unavailable", "Unavailable"),
            YtDlpErrorType.VideoUnavailable => ("Video unavailable", "Unavailable"),
            YtDlpErrorType.NetworkError => ("Network error", "Network"),
            YtDlpErrorType.VpnRouteUnavailable => ("VPN route unavailable", "Network"),
            YtDlpErrorType.BotDetection => ("Verification required", "Access"),
            YtDlpErrorType.AuthRequired => ("Sign-in required", "Access"),
            YtDlpErrorType.GeoBlocked => ("Region restricted", "Access"),
            YtDlpErrorType.RateLimited => ("Rate limited", "Access"),
            YtDlpErrorType.AccessBlocked => ("Access blocked", "Access"),
            YtDlpErrorType.YouTubeError => ("YouTube download error", "Provider"),
            YtDlpErrorType.FormatUnavailable => ("Format unavailable", "Provider"),
            YtDlpErrorType.ExtractorError => ("Download tool error", "Provider"),
            YtDlpErrorType.ConversionFailed => ("FFmpeg conversion failed", "Provider"),
            YtDlpErrorType.OutdatedYtDlp => ("yt-dlp needs an update", "Provider"),
            YtDlpErrorType.InsufficientDiskSpace => ("Low disk space", "Other"),
            _ => ("Unclassified error", "Other")
        };

        Classes.Set("Unavailable", category == "Unavailable");
        Classes.Set("Network", category == "Network");
        Classes.Set("Access", category == "Access");
        Classes.Set("Provider", category == "Provider");
        Text = label;
        ToolTip.SetTip(this, message);
    }
}
