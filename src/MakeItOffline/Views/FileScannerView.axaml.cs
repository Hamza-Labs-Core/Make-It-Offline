using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.ViewModels;
using Serilog;

namespace MakeItOffline.Avalonia.Views;

public partial class FileScannerView : Window
{
    /// <summary>
    /// Event raised when scan completes successfully and changes were saved
    /// </summary>
    public event EventHandler? ScanCompleted;

    public FileScannerView()
    {
        InitializeComponent();
        var viewModel = new FileScannerViewModel();
        viewModel.ScanCompletedSuccessfully += OnScanCompletedSuccessfully;
        DataContext = viewModel;

        // Cancel scan when window is closing
        Closing += OnWindowClosing;
    }

    private void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is FileScannerViewModel vm && vm.IsScanning)
        {
            Log.Information("FileScannerView closing - cancelling active scan");
            vm.CancelScanIfRunning();
        }
    }

    private void OnScanCompletedSuccessfully(object? sender, EventArgs e)
    {
        // Raise event to notify parent window that scan completed
        ScanCompleted?.Invoke(this, EventArgs.Empty);
    }

    private async void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Tartube Downloads Folder",
            AllowMultiple = false
        });

        if (folders.Count > 0 && DataContext is FileScannerViewModel vm)
        {
            var selectedFolder = folders[0];

            // [GTK NETWORK TEST] Log raw URI information
            Log.Information("=== File Dialog Path Analysis (FileScannerView) ===");
            Log.Information("Raw URI: {Uri}", selectedFolder.Path);
            Log.Information("URI Scheme: {Scheme}", selectedFolder.Path.Scheme);
            Log.Information("URI IsAbsoluteUri: {IsAbsolute}", selectedFolder.Path.IsAbsoluteUri);
            Log.Information("URI AbsolutePath: {AbsolutePath}", selectedFolder.Path.AbsolutePath);
            Log.Information("URI LocalPath: {LocalPath}", selectedFolder.Path.LocalPath);

            // Try local path first (regular filesystems)
            var folderPath = selectedFolder.TryGetLocalPath();
            Log.Information("TryGetLocalPath() result: {LocalPath}", folderPath ?? "(null)");

            // If local path is null, try to get the network path from the Uri
            if (string.IsNullOrEmpty(folderPath))
            {
                Log.Information("TryGetLocalPath() returned null - handling network location");

                // Handle network locations (SMB, etc.)
                var uri = selectedFolder.Path;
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

                vm.DownloadsPath = folderPath;
            }
            else
            {
                Log.Warning("Could not determine path from file dialog");
                Log.Information("=== End Path Analysis ===");
            }
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
