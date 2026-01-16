using System;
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

        // Subscribe to Close command to close the window when button is clicked
        viewModel.CloseRequested += (_, _) => Close();
    }
}
