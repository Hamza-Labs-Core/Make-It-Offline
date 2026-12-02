using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.ViewModels.Settings;
using MakeItOffline.Avalonia.Views.Settings;

namespace MakeItOffline.Avalonia.Views;

/// <summary>
/// Settings: shows the chosen page, or while searching every page with matching settings, and only those
/// settings. Below <see cref="NarrowWidth"/> the page list becomes a drop-down and controls go under their text.
/// </summary>
public partial class SettingsView : UserControl
{
    /// <summary>Narrower than this, the page list is a drop-down.</summary>
    public const double NarrowWidth = 640;

    private SettingsViewModel? _screen;
    private readonly Dictionary<Expander, bool> _expandedBeforeSearch = new();

    public SettingsView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => UpdateNarrow(e.NewSize.Width);
    }

    private IEnumerable<SettingsPage> AllPages => Pages.Children.OfType<SettingsPage>();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_screen != null)
        {
            _screen.PropertyChanged -= Screen_PropertyChanged;
            _screen.WasReset -= Screen_WasReset;
        }

        _screen = (DataContext as MainWindowViewModel)?.SettingsScreen;
        if (_screen != null)
        {
            _screen.PropertyChanged += Screen_PropertyChanged;
            _screen.WasReset += Screen_WasReset;
        }

        ShowPages();
    }

    private void Screen_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SettingsViewModel.SelectedCategory) or nameof(SettingsViewModel.SearchText))
        {
            ShowPages();
        }
        else if (e.PropertyName == nameof(SettingsViewModel.IsNarrow))
        {
            Root.Classes.Set("SettingsNarrow", _screen?.IsNarrow == true);
        }
    }

    // A reset can show or hide rows, so the search counts again
    private void Screen_WasReset(SettingsSection? section) => Dispatcher.UIThread.Post(ShowPages);

    /// <summary>
    /// Show the chosen page, or the pages and settings that match the search.
    /// </summary>
    private void ShowPages()
    {
        if (_screen == null)
        {
            return;
        }

        var searching = _screen.IsSearching;
        Root.Classes.Set("SettingsSearching", searching);
        RememberOrRestoreExpanders(searching);

        var matches = new Dictionary<SettingsSection, int>();
        foreach (var page in AllPages)
        {
            var count = 0;
            foreach (var row in page.GetLogicalDescendants().OfType<SettingRow>())
            {
                var match = !searching || (SettingsSearch.Matches(_screen.SearchText, row.SearchTexts) && IsAvailable(row, page));
                row.IsFilteredOut = !match;
                if (searching && match)
                {
                    count++;
                    ExpandAround(row, page);
                }
            }

            matches[page.Section] = count;
            page.IsVisible = searching ? count > 0 : page.Section == _screen.SelectedCategory?.Section;
        }

        if (searching)
        {
            _screen.ReportMatches(matches);
        }

        ContentScroll.ScrollToHome();
    }

    /// <summary>A row counts when the settings it depends on are on; a hidden row is not offered by search.</summary>
    private static bool IsAvailable(Control row, SettingsPage page)
    {
        for (ILogical? current = row; current != null && current != page; current = current.LogicalParent)
        {
            if (current is Control { IsVisible: false })
            {
                return false;
            }
        }

        return true;
    }

    private static void ExpandAround(Control row, SettingsPage page)
    {
        foreach (var expander in row.GetLogicalAncestors().TakeWhile(a => a != page).OfType<Expander>())
        {
            expander.IsExpanded = true;
        }
    }

    /// <summary>Search opens the advanced parts that have matches; leaving the search closes them again.</summary>
    private void RememberOrRestoreExpanders(bool searching)
    {
        if (searching && _expandedBeforeSearch.Count == 0)
        {
            foreach (var expander in AllPages.SelectMany(p => p.GetLogicalDescendants().OfType<Expander>()))
            {
                _expandedBeforeSearch[expander] = expander.IsExpanded;
            }
        }
        else if (!searching && _expandedBeforeSearch.Count > 0)
        {
            foreach (var (expander, expanded) in _expandedBeforeSearch)
            {
                expander.IsExpanded = expanded;
            }

            _expandedBeforeSearch.Clear();
        }
    }

    /// <summary>Enter goes to the first matching setting; Escape clears the search.</summary>
    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_screen == null)
        {
            return;
        }

        if (e.Key == Key.Escape && _screen.IsSearching)
        {
            _screen.ClearSearchCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            var first = AllPages.Where(p => p.IsVisible)
                .SelectMany(p => p.GetLogicalDescendants().OfType<SettingRow>())
                .FirstOrDefault(r => !r.IsFilteredOut && r.IsEffectivelyVisible);
            if (first != null)
            {
                first.BringIntoView();
                (first.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(c => c.Focusable && c.IsEffectivelyEnabled)
                 ?? first).Focus();
            }

            e.Handled = true;
        }
    }

    private void UpdateNarrow(double width)
    {
        if (_screen == null || width <= 0)
        {
            return;
        }

        _screen.IsNarrow = width < NarrowWidth;
    }
}
