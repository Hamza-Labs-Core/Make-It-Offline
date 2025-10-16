using Avalonia.Controls;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

/// <summary>
/// Dialog for translating subtitle files
/// </summary>
public partial class TranslateSubtitleDialog : Window
{
    public TranslateSubtitleDialog()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Close the dialog with the CloseCommand
    /// </summary>
    private void OnCloseCommand()
    {
        // TODO: Restore when TranslateSubtitleDialogViewModel is implemented
        // if (DataContext is TranslateSubtitleDialogViewModel viewModel)
        // {
        //     // Subscribe to CloseCommand to actually close the window
        //     viewModel.CloseCommand.Execute(null);
        // }
        Close();
    }
}
