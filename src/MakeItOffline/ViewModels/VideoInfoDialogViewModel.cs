using System;
using System.IO;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Models.Data;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;

namespace MakeItOffline.Avalonia.ViewModels;

public partial class VideoInfoDialogViewModel : ObservableObject
{
    [ObservableProperty]
    private Video _video;

    public event EventHandler? CloseRequested;

    public VideoInfoDialogViewModel(Video video)
    {
        _video = video;
    }

    // Computed properties for display
    public string Title => Video.Title;
    public string Url => Video.Url ?? string.Empty;
    public string Description => Video.Description ?? "No description available";
    public string Uploader => Video.Uploader ?? "Unknown";
    public string ChannelName => Video.Channel?.Name ?? Video.Uploader ?? "Unknown";
    public string Status => Video.Status.ToString();
    public string FilePath => Video.FilePath ?? "Not downloaded";
    public string ThumbnailPath => Video.ThumbnailFilePath ?? Video.ThumbnailUrl ?? string.Empty;

    public string Duration => Video.Duration.HasValue
        ? Video.Duration.Value.ToString(@"hh\:mm\:ss")
        : "Unknown";

    public string FileSize => Video.FileSizeBytes.HasValue
        ? FormatFileSize(Video.FileSizeBytes.Value)
        : "Unknown";

    public string Format => Video.Format ?? "Unknown";
    public string Quality => Video.Quality ?? "Unknown";

    public string UploadDate => Video.UploadDate.HasValue
        ? Video.UploadDate.Value.ToString("yyyy-MM-dd")
        : "Unknown";

    public string DownloadedAt => Video.DownloadedAt.HasValue
        ? Video.DownloadedAt.Value.ToString("yyyy-MM-dd HH:mm")
        : "Not downloaded";

    public string ViewCount => Video.ViewCount.HasValue
        ? Video.ViewCount.Value.ToString("N0")
        : "Unknown";

    public string LikeCount => Video.LikeCount.HasValue
        ? Video.LikeCount.Value.ToString("N0")
        : "Unknown";

    public bool HasFilePath => !string.IsNullOrEmpty(Video.FilePath) && File.Exists(Video.FilePath);
    public bool HasUrl => !string.IsNullOrEmpty(Video.Url);
    public bool HasThumbnail => !string.IsNullOrEmpty(Video.ThumbnailFilePath) || !string.IsNullOrEmpty(Video.ThumbnailUrl);
    public bool IsFavorite => Video.IsFavorite;

    [RelayCommand]
    private void OpenUrl()
    {
        if (!string.IsNullOrEmpty(Video.Url))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Video.Url,
                    UseShellExecute = true
                });
            }
            catch { }
        }
    }

    [RelayCommand]
    private void OpenFolder()
    {
        if (!string.IsNullOrEmpty(Video.FilePath) && File.Exists(Video.FilePath))
        {
            try
            {
                var folder = Path.GetDirectoryName(Video.FilePath);
                if (!string.IsNullOrEmpty(folder))
                {
                    if (OperatingSystem.IsWindows())
                    {
                        Process.Start("explorer.exe", $"/select,\"{Video.FilePath}\"");
                    }
                    else if (OperatingSystem.IsMacOS())
                    {
                        Process.Start("open", $"-R \"{Video.FilePath}\"");
                    }
                    else
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = folder,
                            UseShellExecute = true
                        });
                    }
                }
            }
            catch { }
        }
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task CopyUrl()
    {
        if (!string.IsNullOrEmpty(Video.Url))
        {
            try
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    var clipboard = desktop.MainWindow?.Clipboard;
                    if (clipboard != null)
                    {
                        await clipboard.SetTextAsync(Video.Url);
                    }
                }
            }
            catch { }
        }
    }

    [RelayCommand]
    private void Close()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
