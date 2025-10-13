using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MakeItOffline.Avalonia.ViewModels;

namespace MakeItOffline.Avalonia.Views;

public partial class SearchView : UserControl
{
    public SearchView()
    {
        InitializeComponent();
    }

    private void SuggestionItem_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is TextBlock textBlock && textBlock.DataContext is string suggestion)
        {
            if (DataContext is SearchViewModel viewModel)
            {
                viewModel.ApplySuggestionCommand.Execute(suggestion);
            }
        }
    }
}
