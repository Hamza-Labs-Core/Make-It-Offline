using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

/// <summary>Window for Library → Repair split downloads.</summary>
public partial class SplitDownloadRepairView : Window
{
    public SplitDownloadRepairView()
    {
        InitializeComponent();
    }

    public SplitDownloadRepairView(SplitDownloadRepairViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += Close;
    }

    private async void BrowseFolder_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is not SplitDownloadRepairViewModel vm)
                return;

            var folder = await FilePickers.PickFolderAsync(this, new FolderPickerOpenOptions
            {
                Title = "Select folder to scan for split downloads",
                AllowMultiple = false
            });
            if (!string.IsNullOrWhiteSpace(folder))
            {
                vm.CustomFolderPath = folder;
                vm.UseCustomFolder = true;
            }
        }
        catch (Exception ex)
        {
            LoggerService.ForContext<SplitDownloadRepairView>().LogError(ex, "Could not pick folder for split download repair");
        }
    }

    private void PlayRepaired_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is Button { DataContext: SplitDownloadRow { PlayPath: { } path } } && File.Exists(path))
            {
                if (OperatingSystem.IsWindows())
                    SystemShell.Start("explorer.exe", $"\"{path}\"");
                else if (OperatingSystem.IsMacOS())
                    SystemShell.Start("open", $"\"{path}\"");
                else
                    SystemShell.Start("xdg-open", $"\"{path}\"");
            }
        }
        catch (Exception ex)
        {
            LoggerService.ForContext<SplitDownloadRepairView>().LogError(ex, "Could not open repaired video file");
        }
    }
}
