using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class QueueView : UserControl
{
    public QueueView()
    {
        InitializeComponent();
    }

    /// <summary>Plays a finished download in the app's player.</summary>
    private async void PlayDownload_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: DownloadItem item } || DataContext is not QueueViewModel viewModel ||
            TopLevel.GetTopLevel(this) is not Window owner)
            return;
        var video = await viewModel.GetDownloadedVideoAsync(item);
        if (video != null)
            await PlayerWindow.ShowAsync(owner, video);
    }

    private void CloseTerminal_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is TerminalInstance terminal)
        {
            TerminalService.Instance.CloseTerminal(terminal);
        }
    }

    private async void CopyTerminalOutput_Click(object? sender, RoutedEventArgs e)
    {
        var output = TerminalService.Instance.SelectedTerminal?.Output;
        if (string.IsNullOrEmpty(output))
            return;

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard == null)
            return;

        await clipboard.SetTextAsync(output);

        if (sender is Button button)
        {
            button.Content = "Copied";
            await Task.Delay(1500);
            button.Content = "Copy output";
        }
    }
}
