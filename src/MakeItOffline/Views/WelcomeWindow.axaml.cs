using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class WelcomeWindow : Window
{
    public WelcomeWindow()
    {
        InitializeComponent();
    }

    public WelcomeWindow(WelcomeViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}
