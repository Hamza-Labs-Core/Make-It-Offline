using System;
using System.Collections.Generic;
using MakeItOffline.Avalonia.Exceptions;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Provides user-friendly error messages with actionable guidance
/// </summary>
public static class ErrorMessageProvider
{
    private static readonly Dictionary<string, ErrorMessageInfo> _errorMessages = new()
    {
        ["DOWNLOAD_NetworkError"] = new(
            "Connection Failed",
            "Unable to connect to the server. Please check your internet connection and try again.",
            "• Check your internet connection\n• Try again in a few moments\n• Check if the website is accessible in a browser"),

        ["DOWNLOAD_VideoUnavailable"] = new(
            "Video Not Available",
            "This video is no longer available. It may have been deleted or made private.",
            "• The video may have been removed by the uploader\n• The video may be private or region-locked\n• Check if you can view the video in a web browser"),

        ["DOWNLOAD_UnsupportedSite"] = new(
            "Unsupported Website",
            "This website is not currently supported.",
            "• Check the list of supported sites in Help > Supported Sites\n• Request support for this site on GitHub"),

        ["DOWNLOAD_InsufficientDiskSpace"] = new(
            "Not Enough Disk Space",
            "You don't have enough free disk space to download this video.",
            "• Free up disk space by deleting unnecessary files\n• Change the download location to a drive with more space\n• Delete old downloaded videos from the library"),

        ["DOWNLOAD_AuthenticationRequired"] = new(
            "Login Required",
            "This video requires authentication. Please provide login credentials.",
            "• Go to Settings > Account and add your login credentials\n• Some videos require a premium account\n• Ensure your credentials are correct"),

        ["DOWNLOAD_RateLimited"] = new(
            "Too Many Requests",
            "The server has rate-limited your requests. Please wait and try again later.",
            "• Wait a few minutes before trying again\n• Reduce the number of concurrent downloads\n• The website may be experiencing high traffic"),

        ["DOWNLOAD_YtDlpNotFound"] = new(
            "yt-dlp Not Found",
            "The yt-dlp downloader is not installed or not found.",
            "• Install yt-dlp from https://github.com/yt-dlp/yt-dlp\n• Ensure yt-dlp is in your system PATH\n• Manually specify the yt-dlp path in Settings"),

        ["DOWNLOAD_OutdatedYtDlp"] = new(
            "yt-dlp Needs an Update",
            "This yt-dlp does not know an option the app uses (for example SponsorBlock).",
            "• Press Update yt-dlp in Settings → Updates, then retry the download\n• Or turn the option off in Settings, e.g. SponsorBlock"),

        ["DATABASE_ConnectionFailed"] = new(
            "Database Connection Failed",
            "Unable to connect to the database. Your videos may not be saved.",
            "• Restart the application\n• Check if the database file is locked by another application\n• Ensure you have write permissions to the application data folder"),

        ["DATABASE_MigrationFailed"] = new(
            "Database Update Failed",
            "Failed to update the database to the latest version.",
            "• Restart the application\n• Your database file may be corrupted\n• You may need to backup and reset the database"),

        ["VALIDATION_FAILED"] = new(
            "Invalid Input",
            "Please check your input and try again.",
            "• Ensure all required fields are filled\n• Check that URLs are valid\n• Follow the format requirements shown"),
    };

    public static ErrorMessageInfo GetMessageInfo(string errorCode)
    {
        return _errorMessages.TryGetValue(errorCode, out var info)
            ? info
            : new ErrorMessageInfo(
                "Error",
                "An unexpected error occurred.",
                "• Try again\n• Restart the application if the problem persists\n• Report this issue on GitHub");
    }

    /// <summary>
    /// The message a failed download shows: yt-dlp's own words, plus what to do when the cause is one the user
    /// can fix here (an outdated yt-dlp: press Update yt-dlp).
    /// </summary>
    /// <summary>What a failed download that needs a login says; the queue row and the toast offer Add login.</summary>
    public const string NeedsLoginText = "This site needs a login. Press Add login to save one, then retry.";

    public static string DescribeYtDlpFailure(YtDlpErrorType errorType, string message)
    {
        if (errorType == YtDlpErrorType.AuthRequired)
            return message.Contains(NeedsLoginText, StringComparison.Ordinal) ? message : message + "\n" + NeedsLoginText;
        if (errorType != YtDlpErrorType.OutdatedYtDlp || message.Contains("Update yt-dlp", StringComparison.Ordinal))
            return message;
        var info = GetMessageInfo("DOWNLOAD_OutdatedYtDlp");
        return $"{message}\n{info.Message} Press Update yt-dlp in Settings → Updates, then retry.";
    }

    public static ErrorMessageInfo GetMessageInfo(MakeItOfflineException exception)
    {
        return GetMessageInfo(exception.ErrorCode);
    }
}

public record ErrorMessageInfo(
    string Title,
    string Message,
    string Suggestions);
