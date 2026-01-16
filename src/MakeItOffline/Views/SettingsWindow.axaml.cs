using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Serilog;

namespace MakeItOffline.Avalonia.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
    }

    private async void BrowseDownloadFolder_Click(object? sender, RoutedEventArgs e)
    {
        var folderPickerOptions = new FolderPickerOpenOptions
        {
            Title = "Select Download Folder",
            AllowMultiple = false
        };

        var folders = await StorageProvider.OpenFolderPickerAsync(folderPickerOptions);

        if (folders.Count > 0 && DataContext is MainWindowViewModel viewModel)
        {
            var folder = folders[0];

            // [GTK NETWORK TEST] Log raw URI information
            Log.Information("=== File Dialog Path Analysis (SettingsWindow) ===");
            Log.Information("Raw URI: {Uri}", folder.Path);
            Log.Information("URI Scheme: {Scheme}", folder.Path.Scheme);
            Log.Information("URI IsAbsoluteUri: {IsAbsolute}", folder.Path.IsAbsoluteUri);
            Log.Information("URI AbsolutePath: {AbsolutePath}", folder.Path.AbsolutePath);
            Log.Information("URI LocalPath: {LocalPath}", folder.Path.LocalPath);

            // Try local path first (regular filesystems)
            var folderPath = folder.TryGetLocalPath();
            Log.Information("TryGetLocalPath() result: {LocalPath}", folderPath ?? "(null)");

            // If local path is null, try to get the network path from the Uri
            if (string.IsNullOrEmpty(folderPath))
            {
                Log.Information("TryGetLocalPath() returned null - handling network location");

                // Handle network locations (SMB, etc.)
                var uri = folder.Path;
                if (uri.IsAbsoluteUri)
                {
                    if (uri.IsUnc || uri.Scheme == "file")
                    {
                        // For UNC paths like \\server\share or file:///server/share
                        folderPath = uri.LocalPath;
                        Log.Information("Using LocalPath for UNC/file scheme: {Path}", folderPath);
                    }
                    else if (uri.Scheme == "smb" || uri.Scheme == "afp" || uri.Scheme == "nfs")
                    {
                        // For network protocols, convert to local path format
                        folderPath = uri.AbsolutePath;
                        Log.Information("Using AbsolutePath for {Scheme} scheme: {Path}", uri.Scheme, folderPath);
                    }
                    else
                    {
                        // Fallback to absolute path
                        folderPath = uri.AbsolutePath;
                        Log.Information("Using AbsolutePath fallback for {Scheme} scheme: {Path}", uri.Scheme, folderPath);
                    }
                }
            }

            if (!string.IsNullOrEmpty(folderPath))
            {
                // Test if path is accessible
                var pathExists = Directory.Exists(folderPath);
                Log.Information("Final path: {Path}", folderPath);
                Log.Information("Directory.Exists(): {Exists}", pathExists);

                if (pathExists)
                {
                    Log.Information("✓ Path is accessible - FUSE mount or local path working");
                }
                else
                {
                    Log.Warning("✗ Path is NOT accessible - may need GIO/glib handling");
                }

                Log.Information("=== End Path Analysis ===");

                viewModel.Settings.DownloadFolder = folderPath;

                // Auto-save settings after browsing
                await viewModel.SaveSettingsCommand.ExecuteAsync(null);
            }
            else
            {
                Log.Warning("Could not determine path from file dialog");
                Log.Information("=== End Path Analysis ===");
            }
        }
    }

    private async void ExportData_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var saveOptions = new FilePickerSaveOptions
            {
                Title = "Export Library Data",
                SuggestedFileName = ExportService.GetDefaultExportFileName(),
                DefaultExtension = "json",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("JSON Files") { Patterns = new[] { "*.json" } },
                    new FilePickerFileType("All Files") { Patterns = new[] { "*.*" } }
                }
            };

            var file = await StorageProvider.SaveFilePickerAsync(saveOptions);
            if (file != null)
            {
                var filePath = file.TryGetLocalPath();
                if (!string.IsNullOrEmpty(filePath))
                {
                    var exportService = new ExportService();
                    var result = await exportService.ExportAllDataAsync(filePath);

                    if (result.Success)
                    {
                        Log.Information("Export completed: {Message}", result.Message);

                        // Show success message
                        await ShowMessageAsync("Export Successful",
                            $"Data exported successfully!\n\n" +
                            $"Videos: {result.VideosExported}\n" +
                            $"Channels: {result.ChannelsExported}\n" +
                            $"Playlists: {result.PlaylistsExported}\n" +
                            $"Tags: {result.TagsExported}\n" +
                            $"Folders: {result.FoldersExported}\n" +
                            $"Rules: {result.RulesExported}\n" +
                            $"Schedules: {result.SchedulesExported}\n\n" +
                            $"File: {filePath}");
                    }
                    else
                    {
                        Log.Error("Export failed: {Message}", result.Message);
                        await ShowMessageAsync("Export Failed", result.Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during export");
            await ShowMessageAsync("Export Error", $"An error occurred: {ex.Message}");
        }
    }

    private void OpenDataFolder_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var dataFolder = Path.GetDirectoryName(MakeItOfflineDbContext.DatabasePath);
            if (!string.IsNullOrEmpty(dataFolder) && Directory.Exists(dataFolder))
            {
                // Open folder in file explorer
                if (OperatingSystem.IsWindows())
                {
                    Process.Start("explorer.exe", dataFolder);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    Process.Start("open", dataFolder);
                }
                else if (OperatingSystem.IsLinux())
                {
                    Process.Start("xdg-open", dataFolder);
                }

                Log.Information("Opened data folder: {Path}", dataFolder);
            }
            else
            {
                Log.Warning("Data folder does not exist: {Path}", dataFolder);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error opening data folder");
        }
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 400,
            Height = 300,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new ScrollViewer
            {
                Content = new TextBlock
                {
                    Text = message,
                    TextWrapping = global::Avalonia.Media.TextWrapping.Wrap,
                    Margin = new Thickness(20)
                }
            }
        };

        await dialog.ShowDialog(this);
    }
}
