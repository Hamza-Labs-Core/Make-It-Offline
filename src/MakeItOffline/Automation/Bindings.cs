using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// Tells what a control is bound to.
/// </summary>
public static class Bindings
{
    private static readonly AvaloniaProperty[] ValueProperties =
    [
        TextBox.TextProperty, NumericUpDown.ValueProperty, RangeBase.ValueProperty, ToggleButton.IsCheckedProperty,
        SelectingItemsControl.SelectedValueProperty, SelectingItemsControl.SelectedItemProperty,
        DatePicker.SelectedDateProperty, TimePicker.SelectedTimeProperty, Expander.IsExpandedProperty
    ];

    /// <summary>
    /// The path of a binding, or nothing when the property is not bound.
    /// </summary>
    public static string GetPath(AvaloniaObject target, AvaloniaProperty property)
    {
        var expression = BindingOperations.GetBindingExpressionBase(target, property);
        return expression?.GetType().GetProperty("Description")?.GetValue(expression) as string ?? string.Empty;
    }

    /// <summary>
    /// The name of the command that a control runs.
    /// </summary>
    public static string GetCommandName(Control control)
    {
        var path = control switch
        {
            Button => GetPath(control, Button.CommandProperty),
            MenuItem => GetPath(control, MenuItem.CommandProperty),
            _ => string.Empty
        };
        return Regex.Match(path, @"\w+Command\b").Value;
    }

    /// <summary>
    /// The name of what a field shows.
    /// </summary>
    public static string GetValueName(Control control)
    {
        var path = ValueProperties.Select(p => GetPath(control, p)).FirstOrDefault(p => p.Length > 0) ?? string.Empty;
        return Regex.Match(path, @"(\w+)\W*$").Groups[1].Value;
    }

    /// <summary>
    /// Whether something is only shown while the mouse is over it.
    /// </summary>
    public static bool IsShownOnHover(Visual visual) => GetPath(visual, Visual.IsVisibleProperty).Contains("IsPointerOver");
}
