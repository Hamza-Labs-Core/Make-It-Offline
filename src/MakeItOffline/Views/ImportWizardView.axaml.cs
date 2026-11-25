using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.Services;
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

        var file = await FilePickers.PickFileAsync(this, filePickerOptions);

        if (file != null && DataContext is ImportWizardViewModel viewModel)
        {
            viewModel.SetSelectedFile(file);
        }
    }


    private async void BrowseDownloadsFolder_Click(object? sender, RoutedEventArgs e)
    {
        var folderPickerOptions = new FolderPickerOpenOptions
        {
            Title = "Select Tartube Downloads Folder",
            AllowMultiple = false
        };

        var folder = await FilePickers.PickFolderAsync(this, folderPickerOptions);

        if (folder != null && DataContext is ImportWizardViewModel viewModel)
        {
            viewModel.TartubeDownloadsPath = folder;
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
