using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using System;
using System.Windows.Input;

namespace MakeItOffline.Avalonia.Views.Controls;

/// <summary>
/// Reusable tag chip control for displaying individual tags.
/// Supports selection, removal, and click events.
/// </summary>
public partial class TagChipControl : UserControl
{
    // Avalonia styled properties
    public static readonly StyledProperty<bool> ShowRemoveProperty =
        AvaloniaProperty.Register<TagChipControl, bool>(nameof(ShowRemove), false);

    public static readonly StyledProperty<ICommand?> RemoveCommandProperty =
        AvaloniaProperty.Register<TagChipControl, ICommand?>(nameof(RemoveCommand));

    public static readonly StyledProperty<ICommand?> ChipClickCommandProperty =
        AvaloniaProperty.Register<TagChipControl, ICommand?>(nameof(ChipClickCommand));

    /// <summary>
    /// Gets or sets whether the remove button is visible.
    /// </summary>
    public bool ShowRemove
    {
        get => GetValue(ShowRemoveProperty);
        set => SetValue(ShowRemoveProperty, value);
    }

    /// <summary>
    /// Gets or sets the command to execute when the remove button is clicked.
    /// </summary>
    public ICommand? RemoveCommand
    {
        get => GetValue(RemoveCommandProperty);
        set => SetValue(RemoveCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the command to execute when the chip is clicked.
    /// </summary>
    public ICommand? ChipClickCommand
    {
        get => GetValue(ChipClickCommandProperty);
        set => SetValue(ChipClickCommandProperty, value);
    }

    public TagChipControl()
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
        // Setup property changed handlers
        this.GetObservable(ShowRemoveProperty).Subscribe(OnShowRemoveChanged);

        // Setup click handler on the chip border
        var chipBorder = this.FindControl<Border>("ChipBorder");
        if (chipBorder != null)
        {
            chipBorder.PointerPressed += OnChipClicked;
        }

        // Setup remove button click handler
        var removeButton = this.FindControl<Button>("RemoveButton");
        if (removeButton != null)
        {
            removeButton.Click += OnRemoveClicked;
        }
    }

    private void OnShowRemoveChanged(bool showRemove)
    {
        var removeButton = this.FindControl<Button>("RemoveButton");
        if (removeButton != null)
        {
            removeButton.IsVisible = showRemove;
        }
    }

    private void OnChipClicked(object? sender, PointerPressedEventArgs e)
    {
        if (ChipClickCommand?.CanExecute(DataContext) == true)
        {
            ChipClickCommand.Execute(DataContext);
        }
    }

    private void OnRemoveClicked(object? sender, RoutedEventArgs e)
    {
        if (RemoveCommand?.CanExecute(DataContext) == true)
        {
            RemoveCommand.Execute(DataContext);
        }
        // Prevent the event from bubbling up to the chip click handler
        e.Handled = true;
    }
}
