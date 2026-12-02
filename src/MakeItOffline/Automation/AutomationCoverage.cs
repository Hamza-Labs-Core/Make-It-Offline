using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// Remembers which controls commands have found, to prove that none is out of reach.
/// </summary>
public static class AutomationCoverage
{
    private static readonly SortedSet<string> Found = new(StringComparer.Ordinal);

    public static void Record(Control control)
    {
        var labels = string.Join(";", ElementFinder.GetLabels(control).Select(l => l.ReplaceLineEndings(" ").Replace('|', ' ').Replace(';', ' ')));
        Found.Add($"{GetView(control)}|{ElementFinder.GetKind(control)}|{Bindings.GetCommandName(control)}|{Bindings.GetValueName(control)}|{labels}");
    }

    /// <summary>
    /// One line per control: view, kind, command, value and names.
    /// </summary>
    public static string Report() => string.Join(Environment.NewLine, Found);

    private static string GetView(Control control)
    {
        // Menus and lists that float above a window still belong to the view that opened them. A view is a
        // UserControl or Window of its own .axaml file; the building blocks inside views (like a settings row) are not.
        return control.GetSelfAndLogicalAncestors().OfType<Control>()
            .Concat(control.GetSelfAndVisualAncestors().OfType<Control>())
            .Where(c => c is UserControl or Window)
            .Select(c => c.GetType())
            .FirstOrDefault(t => t.Namespace?.Contains(".Views", StringComparison.Ordinal) == true)?.Name ?? string.Empty;
    }
}
