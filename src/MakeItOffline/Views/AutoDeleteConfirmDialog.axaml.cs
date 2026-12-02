using System;
using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels.Settings;

namespace MakeItOffline.Avalonia.Views;

/// <summary>The question before auto-delete is turned on. Closing it is Cancel.</summary>
public partial class AutoDeleteConfirmDialog : Window
{
    public AutoDeleteConfirmDialog()
    {
        InitializeComponent();
    }

    public AutoDeleteConfirmDialog(AutoDeleteConfirmViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += Close;
    }

    protected override void OnClosed(EventArgs e)
    {
        (DataContext as AutoDeleteConfirmViewModel)?.Closed();
        base.OnClosed(e);
    }
}
