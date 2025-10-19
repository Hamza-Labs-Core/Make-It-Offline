using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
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
}
