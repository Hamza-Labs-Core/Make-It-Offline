using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.ViewModels;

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

            // Try local path first (regular filesystems)
            var folderPath = selectedFolder.TryGetLocalPath();

            // If local path is null, try to get the network path from the Uri
            if (string.IsNullOrEmpty(folderPath))
            {
                // Handle network locations (SMB, etc.)
                var uri = selectedFolder.Path;
                if (uri.IsAbsoluteUri)
                {
                    if (uri.IsUnc || uri.Scheme == "file")
                    {
                        // For UNC paths like \\server\share or file:///server/share
                        folderPath = uri.LocalPath;
                    }
                    else if (uri.Scheme == "smb" || uri.Scheme == "afp" || uri.Scheme == "nfs")
                    {
                        // For network protocols, convert to local path format
                        folderPath = uri.AbsolutePath;
                    }
                    else
                    {
                        // Fallback to absolute path
                        folderPath = uri.AbsolutePath;
                    }
                }
            }

            if (!string.IsNullOrEmpty(folderPath))
            {
                vm.DownloadsPath = folderPath;
            }
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
