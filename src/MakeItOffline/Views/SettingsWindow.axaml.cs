using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.ViewModels;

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

            // Try local path first (regular filesystems)
            var folderPath = folder.TryGetLocalPath();

            // If local path is null, try to get the network path from the Uri
            if (string.IsNullOrEmpty(folderPath))
            {
                // Handle network locations (SMB, etc.)
                var uri = folder.Path;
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
                viewModel.Settings.DownloadFolder = folderPath;

                // Auto-save settings after browsing
                await viewModel.SaveSettingsCommand.ExecuteAsync(null);
            }
        }
    }
}
