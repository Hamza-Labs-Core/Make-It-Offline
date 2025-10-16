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

        if (folders.Count > 0)
        {
            var folderPath = folders[0].TryGetLocalPath();
            if (!string.IsNullOrEmpty(folderPath) && DataContext is MainWindowViewModel viewModel)
            {
                viewModel.Settings.DownloadFolder = folderPath;

                // Auto-save settings after browsing
                await viewModel.SaveSettingsCommand.ExecuteAsync(null);
            }
        }
    }
}
