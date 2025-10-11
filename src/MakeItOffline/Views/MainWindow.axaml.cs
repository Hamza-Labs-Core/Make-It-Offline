using Avalonia.Controls;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void ImportFromTartube_Click(object? sender, RoutedEventArgs e)
    {
        var importWizard = new ImportWizardView
        {
            DataContext = new ImportWizardViewModel()
        };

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