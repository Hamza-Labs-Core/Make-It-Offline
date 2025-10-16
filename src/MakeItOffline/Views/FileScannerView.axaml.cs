using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class FileScannerView : Window
{
    public FileScannerView()
    {
        InitializeComponent();
        DataContext = new FileScannerViewModel();
    }

    private async void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Tartube Downloads Folder",
            AllowMultiple = false
        });

        if (folder.Count > 0 && DataContext is FileScannerViewModel vm)
        {
            vm.DownloadsPath = folder[0].Path.LocalPath;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
