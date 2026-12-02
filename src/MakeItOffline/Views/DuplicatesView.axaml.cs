using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class DuplicatesView : Window
{
    public DuplicatesView()
    {
        InitializeComponent();
    }

    public DuplicatesView(DuplicatesViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += Close;
    }
}
