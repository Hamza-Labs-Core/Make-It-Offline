using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class VideoInfoDialog : Window
{
    public VideoInfoDialog()
    {
        InitializeComponent();
    }

    public VideoInfoDialog(VideoInfoDialogViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => Close();
    }
}
