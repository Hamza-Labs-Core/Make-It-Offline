using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Selectable desktop UI layout modes supporting all three redesign directions:
/// A (Cinema Vault), B (Archival Deck), and C (Three-Pane Studio).
/// </summary>
public enum UiLayoutMode
{
    /// <summary>Direction A: unified left navigation rail, global command search bar, featured hero banner, 4-column vault cards, and collapsible right inspector.</summary>
    CinemaVault,

    /// <summary>Direction B: sharp architectural studio chrome, attached top tabs, dense 4-column grid, compact queue table, and docked bottom quick-action bar.</summary>
    ArchivalDeck,

    /// <summary>Direction C: slim top bar with bold active tab pill, contextual left sidebar, spacious 3-column cards, and right inspector drawer.</summary>
    Studio
}

/// <summary>
/// Metadata for a selectable UI layout preset.
/// </summary>
public record UiLayoutInfo(
    string Id,
    UiLayoutMode Mode,
    string DisplayName,
    string ShortLabel,
    string Description)
{
    public static IReadOnlyList<UiLayoutInfo> All { get; } =
    [
        new UiLayoutInfo(
            "CinemaVault",
            UiLayoutMode.CinemaVault,
            "Cinema Vault (A)",
            "Cinema Vault",
            "Unified left rail, global search bar, featured banner, and collapsible video inspector"),
        new UiLayoutInfo(
            "ArchivalDeck",
            UiLayoutMode.ArchivalDeck,
            "Archival Deck (B)",
            "Archival Deck",
            "Sharp square-edged studio chrome, attached top tabs, dense grid, and docked quick-action bar"),
        new UiLayoutInfo(
            "Studio",
            UiLayoutMode.Studio,
            "Three-Pane Studio (C)",
            "Studio",
            "Slim top bar, spacious 3-column cards, quick-action strip, and always-ready inspector")
    ];

    public static UiLayoutMode Parse(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return UiLayoutMode.CinemaVault;

        return All.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.OrdinalIgnoreCase))?.Mode
               ?? UiLayoutMode.CinemaVault;
    }

    public static UiLayoutInfo FromId(string? id) =>
        All.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? All[0];
}
