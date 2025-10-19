using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.ViewModels;
using Serilog;

namespace MakeItOffline.Avalonia.Views;

public partial class ImportWizardView : Window
{
    public ImportWizardView()
    {
        InitializeComponent();

        // Subscribe to DataContextChanged to wire up hide event
        DataContextChanged += (s, e) =>
        {
            if (DataContext is ImportWizardViewModel vm)
            {
                // When ViewModel requests hide, hide the window
                vm.RequestHideWindow += (_, __) => Hide();
            }
        };
    }

    private async void BrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        var filePickerOptions = new FilePickerOpenOptions
        {
            Title = "Select Tartube Database or JSON Export",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Tartube Database")
                {
                    Patterns = new[] { "*.db" }
                },
                new FilePickerFileType("JSON Files")
                {
                    Patterns = new[] { "*.json" }
                },
                new FilePickerFileType("All Files")
                {
                    Patterns = new[] { "*.*" }
                }
            }
        };

        var files = await StorageProvider.OpenFilePickerAsync(filePickerOptions);

        if (files.Count > 0)
        {
            var selectedFile = files[0];

            // [GTK NETWORK TEST] Log raw URI information
            Log.Information("=== File Dialog Path Analysis (ImportWizardView) ===");
            Log.Information("Raw URI: {Uri}", selectedFile.Path);
            Log.Information("URI Scheme: {Scheme}", selectedFile.Path.Scheme);
            Log.Information("URI IsAbsoluteUri: {IsAbsolute}", selectedFile.Path.IsAbsoluteUri);
            Log.Information("URI AbsolutePath: {AbsolutePath}", selectedFile.Path.AbsolutePath);
            Log.Information("URI LocalPath: {LocalPath}", selectedFile.Path.LocalPath);

            var filePath = selectedFile.TryGetLocalPath();
            Log.Information("TryGetLocalPath() result: {LocalPath}", filePath ?? "(null)");

            // If local path is null, try to extract from URI
            if (string.IsNullOrEmpty(filePath))
            {
                Log.Information("TryGetLocalPath() returned null - attempting URI extraction");
                var uri = selectedFile.Path;
                if (uri.IsAbsoluteUri)
                {
                    filePath = uri.LocalPath;
                    Log.Information("Using URI.LocalPath: {Path}", filePath);
                }
            }

            if (!string.IsNullOrEmpty(filePath))
            {
                // Test if path is accessible
                var fileExists = File.Exists(filePath);
                Log.Information("Final path: {Path}", filePath);
                Log.Information("File.Exists(): {Exists}", fileExists);

                if (fileExists)
                {
                    Log.Information("✓ File is accessible - FUSE mount or local path working");
                }
                else
                {
                    Log.Warning("✗ File is NOT accessible - may need GIO/glib handling");
                }

                Log.Information("=== End Path Analysis ===");

                if (DataContext is ImportWizardViewModel viewModel)
                {
                    viewModel.SetSelectedFile(filePath);
                }
            }
            else
            {
                Log.Warning("Could not determine file path from file dialog");
                Log.Information("=== End Path Analysis ===");
            }
        }
    }


    private async void BrowseDownloadsFolder_Click(object? sender, RoutedEventArgs e)
    {
        var folderPickerOptions = new FolderPickerOpenOptions
        {
            Title = "Select Tartube Downloads Folder",
            AllowMultiple = false
        };

        var folders = await StorageProvider.OpenFolderPickerAsync(folderPickerOptions);

        if (folders.Count > 0)
        {
            var selectedFolder = folders[0];

            // Log path information for debugging (especially network paths)
            Log.Information("=== Folder Picker Path Analysis (Downloads Folder) ===");
            Log.Information("Raw URI: {Uri}", selectedFolder.Path);
            Log.Information("URI Scheme: {Scheme}", selectedFolder.Path.Scheme);
            Log.Information("URI LocalPath: {LocalPath}", selectedFolder.Path.LocalPath);

            var folderPath = selectedFolder.TryGetLocalPath();
            Log.Information("TryGetLocalPath() result: {LocalPath}", folderPath ?? "(null)");

            // If local path is null, try to extract from URI
            if (string.IsNullOrEmpty(folderPath))
            {
                Log.Information("TryGetLocalPath() returned null - attempting URI extraction");
                var uri = selectedFolder.Path;
                if (uri.IsAbsoluteUri)
                {
                    folderPath = uri.LocalPath;
                    Log.Information("Using URI.LocalPath: {Path}", folderPath);
                }
            }

            if (!string.IsNullOrEmpty(folderPath))
            {
                // Test if folder is accessible
                var folderExists = Directory.Exists(folderPath);
                Log.Information("Final path: {Path}", folderPath);
                Log.Information("Directory.Exists(): {Exists}", folderExists);

                if (folderExists)
                {
                    Log.Information("✓ Folder is accessible - network path or local path working");
                }
                else
                {
                    Log.Warning("✗ Folder is NOT accessible");
                }

                Log.Information("=== End Path Analysis ===");

                if (DataContext is ImportWizardViewModel viewModel)
                {
                    viewModel.TartubeDownloadsPath = folderPath;
                }
            }
            else
            {
                Log.Warning("Could not determine folder path from folder picker");
                Log.Information("=== End Path Analysis ===");
            }
        }
    }

    private void Close_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ImportWizardViewModel viewModel)
        {
            viewModel.Close();
        }
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is ImportWizardViewModel viewModel)
        {
            viewModel.Close();
        }
        base.OnClosed(e);
    }
}
