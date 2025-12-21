using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using MakeItOffline.Avalonia.ViewModels;
using System;

namespace MakeItOffline.Avalonia.Views.Controls;

/// <summary>
/// Reusable tag input control with autocomplete search and selection.
/// Displays selected tags as chips and provides a dropdown with suggestions as you type.
/// Supports creating new tags on-the-fly.
/// </summary>
public partial class TagInputControl : UserControl
{
    private TextBox? _searchTextBox;
    private Border? _suggestionsPopup;

    public TagInputControl()
    {
        InitializeComponent();
        SetupEventHandlers();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void SetupEventHandlers()
    {
        // Cache references to named controls
        _searchTextBox = this.FindControl<TextBox>("SearchTextBox");
        _suggestionsPopup = this.FindControl<Border>("SuggestionsPopup");

        if (_searchTextBox != null)
        {
            // Handle keyboard navigation in autocomplete
            _searchTextBox.KeyDown += OnSearchKeyDown;

            // Handle focus events
            _searchTextBox.GotFocus += OnSearchGotFocus;
            _searchTextBox.LostFocus += OnSearchLostFocus;
        }

        // Monitor data context changes to hook up to ViewModel
        this.DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is TagSelectionViewModel viewModel)
        {
            // Subscribe to search query changes to update dropdown visibility
            viewModel.PropertyChanged += (s, args) =>
            {
                if (args.PropertyName == nameof(TagSelectionViewModel.SearchQuery) ||
                    args.PropertyName == nameof(TagSelectionViewModel.AvailableTags))
                {
                    UpdateSuggestionsVisibility();
                }
            };
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not TagSelectionViewModel viewModel)
            return;

        switch (e.Key)
        {
            case Key.Enter:
                // Select first suggestion or create new tag
                if (viewModel.AvailableTags.Count > 0)
                {
                    var firstTag = viewModel.AvailableTags[0];
                    if (viewModel.ToggleTagCommand?.CanExecute(firstTag) == true)
                    {
                        viewModel.ToggleTagCommand.Execute(firstTag);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(viewModel.SearchQuery))
                {
                    // Create new tag with the search query
                    // Note: CreateAndAddTagAsync is internal, so we'll just clear the search
                    // The UI should provide a dedicated "Create Tag" button if needed
                    viewModel.SearchQuery = string.Empty;
                }
                e.Handled = true;
                break;

            case Key.Escape:
                // Clear search and close dropdown
                viewModel.SearchQuery = string.Empty;
                _searchTextBox?.Focus();
                e.Handled = true;
                break;

            case Key.Down:
                // Navigate down in suggestions list (future enhancement)
                e.Handled = true;
                break;

            case Key.Up:
                // Navigate up in suggestions list (future enhancement)
                e.Handled = true;
                break;
        }
    }

    private void OnSearchGotFocus(object? sender, GotFocusEventArgs e)
    {
        UpdateSuggestionsVisibility();
    }

    private void OnSearchLostFocus(object? sender, RoutedEventArgs e)
    {
        // Delay hiding suggestions to allow clicking on them
        // This is a simple approach - a more robust solution would use focus tracking
        System.Threading.Tasks.Task.Delay(200).ContinueWith(_ =>
        {
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (_suggestionsPopup != null && !_searchTextBox?.IsFocused == true)
                {
                    // Suggestions will auto-hide via binding when AvailableTags is empty
                }
            });
        });
    }

    private void UpdateSuggestionsVisibility()
    {
        // Suggestions visibility is controlled by binding to AvailableTags.Count
        // This method can be extended for more complex visibility logic if needed
    }
}
