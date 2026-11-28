using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.Services;

namespace MakeItOffline.Avalonia.Views;

public partial class QueueView : UserControl
{
    public QueueView()
    {
        InitializeComponent();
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
