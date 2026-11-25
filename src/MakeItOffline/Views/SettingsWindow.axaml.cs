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

        var folder = await FilePickers.PickFolderAsync(this, folderPickerOptions);

        if (folder != null && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Settings.DownloadFolder = folder;

            // Auto-save settings after browsing
            await viewModel.SaveSettingsCommand.ExecuteAsync(null);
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

            var filePath = await FilePickers.PickSaveFileAsync(this, saveOptions);
            if (filePath != null)
            {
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
                    SystemShell.Start("explorer.exe", dataFolder);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    SystemShell.Start("open", dataFolder);
                }
                else if (OperatingSystem.IsLinux())
                {
                    SystemShell.Start("xdg-open", dataFolder);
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
