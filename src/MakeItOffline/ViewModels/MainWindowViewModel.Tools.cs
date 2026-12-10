using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.ViewModels;

/// <summary>
/// Settings -> Tools &amp; updates commands for downloader binary presets and FFmpeg version check / install.
/// Kept in a dedicated partial file to keep external-tool management modular.
/// </summary>
public partial class MainWindowViewModel
{
    /// <summary>Common downloader executable presets (yt-dlp, youtube-dl, forks).</summary>
    public IReadOnlyList<string> DownloaderPresets => FFmpegInstallerService.DownloaderPresets;

    /// <summary>Overrideable in unit tests so FFmpeg checks/installs never hit the network or host tools.</summary>
    internal FFmpegInstallerService? FFmpegInstaller { get; set; }

    [ObservableProperty]
    private string _installedFFmpegVersion = "Not checked";

    [ObservableProperty]
    private string _ffmpegStatusText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FFmpegActionWorked), nameof(FFmpegActionFailed))]
    private bool? _ffmpegActionSucceeded;

    public bool FFmpegActionWorked => FfmpegActionSucceeded == true;
    public bool FFmpegActionFailed => FfmpegActionSucceeded == false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFFmpegNotBusy), nameof(FFmpegInstallButtonText))]
    [NotifyCanExecuteChangedFor(nameof(InstallFFmpegCommand))]
    [NotifyCanExecuteChangedFor(nameof(CheckFFmpegVersionCommand))]
    private bool _isInstallingFFmpeg;

    public bool IsFFmpegNotBusy => !IsInstallingFFmpeg;
    public string FFmpegInstallButtonText => IsInstallingFFmpeg ? "Installing…" : "Install / Update FFmpeg";

    /// <summary>Switches the configured downloader binary to one of the known presets.</summary>
    [RelayCommand]
    private async Task SelectDownloaderPresetAsync(string? preset)
    {
        if (string.IsNullOrWhiteSpace(preset))
            return;

        Settings.YtDlpPath = preset.Trim();
        _logger.LogInformation("Selected downloader preset: {Downloader}", Settings.YtDlpPath);
        await _settingsService.SaveSettingsAsync(Settings);
    }

    /// <summary>Checks the configured FFmpeg binary by running <c>ffmpeg -version</c>.</summary>
    [RelayCommand(CanExecute = nameof(IsFFmpegNotBusy))]
    private async Task CheckFFmpegVersionAsync()
    {
        var installer = FFmpegInstaller ?? new FFmpegInstallerService(logger: _logger);
        try
        {
            IsInstallingFFmpeg = true;
            FfmpegActionSucceeded = null;
            FfmpegStatusText = "Checking FFmpeg…";

            var version = await installer.GetInstalledVersionAsync(Settings.FFmpegPath);
            if (!string.IsNullOrWhiteSpace(version))
            {
                InstalledFFmpegVersion = version;
                FfmpegStatusText = $"FFmpeg {version} is ready.";
                FfmpegActionSucceeded = true;
            }
            else
            {
                InstalledFFmpegVersion = "Not found";
                FfmpegStatusText = "FFmpeg was not found at the configured path. Click Install / Update FFmpeg or browse to it.";
                FfmpegActionSucceeded = false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking FFmpeg version");
            FfmpegStatusText = $"Could not check FFmpeg: {ex.Message}";
            FfmpegActionSucceeded = false;
        }
        finally
        {
            IsInstallingFFmpeg = false;
        }
    }

    /// <summary>Downloads and installs the latest official static FFmpeg build into the app's tools folder.</summary>
    [RelayCommand(CanExecute = nameof(IsFFmpegNotBusy))]
    private async Task InstallFFmpegAsync()
    {
        var installer = FFmpegInstaller ?? new FFmpegInstallerService(logger: _logger);
        try
        {
            IsInstallingFFmpeg = true;
            FfmpegActionSucceeded = null;
            FfmpegStatusText = "Downloading FFmpeg…";
            _logger.LogInformation("User started FFmpeg install/update from Settings");

            var progress = new Progress<string>(status => FfmpegStatusText = status);
            var result = await installer.InstallOrUpdateAsync(progress: progress);

            FfmpegStatusText = result.Message;
            FfmpegActionSucceeded = result.Success;

            if (result.Success && !string.IsNullOrWhiteSpace(result.ExecutablePath))
            {
                Settings.FFmpegPath = result.ExecutablePath;
                if (!string.IsNullOrWhiteSpace(result.Version))
                    InstalledFFmpegVersion = result.Version;
                await _settingsService.SaveSettingsAsync(Settings);
                _notificationService?.ShowSuccess("FFmpeg installed", result.Message);
            }
            else if (!result.Success)
            {
                _notificationService?.ShowError("FFmpeg install failed", result.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error installing FFmpeg");
            FfmpegStatusText = $"FFmpeg installation failed: {ex.Message}";
            FfmpegActionSucceeded = false;
        }
        finally
        {
            IsInstallingFFmpeg = false;
        }
    }
}
