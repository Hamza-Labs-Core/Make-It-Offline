using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class ErrorDialog : Window
{
    public ErrorDialog()
    {
        InitializeComponent();
    }

    public ErrorDialog(ErrorDialogViewModel viewModel) : this()
    {
        DataContext = viewModel;

        // Close window when Close command is executed
        viewModel.CloseCommand.Execute(null);
    }
}
