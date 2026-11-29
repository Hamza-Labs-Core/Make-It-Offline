using System;
using System.Diagnostics;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Serilog;

namespace MakeItOffline.Avalonia.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private async void BrowseDownloadFolder_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var folderPickerOptions = new FolderPickerOpenOptions
        {
            Title = "Select Download Folder",
            AllowMultiple = false
        };

        var folder = await FilePickers.PickFolderAsync(topLevel, folderPickerOptions);

        if (folder != null && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Settings.DownloadFolder = folder;

            // Auto-save settings after browsing
            await viewModel.SaveSettingsCommand.ExecuteAsync(null);
        }
    }

    private async void ImportVpnFolder_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null || DataContext is not MainWindowViewModel viewModel)
            return;

        var folder = await FilePickers.PickFolderAsync(topLevel, new FolderPickerOpenOptions
        {
            Title = "Import all Proton WireGuard configs in a folder",
            AllowMultiple = false
        });
        if (folder != null)
            await viewModel.ImportVpnConfigsFromFolderAsync(folder);
    }

    private async void ExportData_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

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

            var filePath = await FilePickers.PickSaveFileAsync(topLevel, saveOptions);
            if (filePath != null)
            {
                if (!string.IsNullOrEmpty(filePath))
                {
                    var exportService = new ExportService();
                    var result = await exportService.ExportAllDataAsync(filePath);

                    if (result.Success)
                    {
                        Log.Information("Export completed: {Message}", result.Message);
                    }
                    else
                    {
                        Log.Error("Export failed: {Message}", result.Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during export");
        }
    }

    private void OpenDataFolder_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var dataFolder = Path.GetDirectoryName(MakeItOfflineDbContext.DatabasePath);
            if (!string.IsNullOrEmpty(dataFolder) && Directory.Exists(dataFolder))
            {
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
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error opening data folder");
        }
    }
}
