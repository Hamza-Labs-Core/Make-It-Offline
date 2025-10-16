using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
    }

    // Constructor for DI
    public MainWindow(MainWindowViewModel viewModel) : this()
    {
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private async void ImportFromTartube_Click(object? sender, RoutedEventArgs e)
    {
        // Resolve ImportWizardViewModel from DI container
        var importViewModel = App.ServiceProvider?.GetRequiredService<ImportWizardViewModel>();

        var importWizard = new ImportWizardView
        {
            DataContext = importViewModel
        };

        // Store reference and connect background service (if MainWindowViewModel is available)
        if (_viewModel != null && importViewModel != null)
        {
            _viewModel.SetImportWizardWindow(importWizard);
            importViewModel.SetBackgroundImportService(_viewModel.GetBackgroundImportService());
        }

        await importWizard.ShowDialog(this);
    }

    private void Exit_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void About_Click(object? sender, RoutedEventArgs e)
    {
        // TODO: Show about dialog
    }
}