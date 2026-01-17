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
}
