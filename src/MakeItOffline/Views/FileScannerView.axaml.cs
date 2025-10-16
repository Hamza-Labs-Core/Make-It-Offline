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
