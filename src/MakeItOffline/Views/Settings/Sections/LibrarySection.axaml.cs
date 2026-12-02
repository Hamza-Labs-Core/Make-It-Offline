using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views.Settings.Sections;

/// <summary>Settings → Library &amp; storage: export, the data folder and backups.</summary>
public partial class LibrarySection : UserControl
{
    private static readonly ILoggerService Logger = LoggerService.ForContext(nameof(LibrarySection));

    public LibrarySection()
    {
        InitializeComponent();
    }

    private async void ExportData_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        try
        {
            var filePath = await FilePickers.PickSaveFileAsync(topLevel, new FilePickerSaveOptions
            {
                Title = "Export Library Data",
                SuggestedFileName = ExportService.GetDefaultExportFileName(),
                DefaultExtension = "json",
                FileTypeChoices =
                [
                    new FilePickerFileType("JSON Files") { Patterns = ["*.json"] },
                    new FilePickerFileType("All Files") { Patterns = ["*.*"] }
                ]
            });
            if (string.IsNullOrEmpty(filePath))
            {
                return;
            }

            viewModel.SettingsScreen.ExportStatus = "Exporting…";
            var result = await new ExportService().ExportAllDataAsync(filePath);
            if (result.Success)
            {
                Logger.LogInformation("Export completed: {Message}", result.Message);
                viewModel.SettingsScreen.ExportStatus = $"Exported to {filePath}";
            }
            else
            {
                Logger.LogError(new InvalidOperationException(result.Message), "Export failed: {Message}", result.Message);
                viewModel.SettingsScreen.ExportStatus = $"The export failed: {result.Message}";
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error during export");
            viewModel.SettingsScreen.ExportStatus = $"The export failed: {ex.Message}";
        }
    }

    private void OpenDataFolder_Click(object? sender, RoutedEventArgs e) =>
        FolderOpener.Open(Path.GetDirectoryName(MakeItOfflineDbContext.DatabasePath));
}
