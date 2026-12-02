using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels.Settings;

namespace MakeItOffline.Avalonia.Views;

/// <summary>"Auto-delete…" of a channel, playlist or library folder.</summary>
public partial class AutoDeleteItemDialog : Window
{
    public AutoDeleteItemDialog()
    {
        InitializeComponent();
    }

    public AutoDeleteItemDialog(AutoDeleteItemViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += Close;
    }
}
