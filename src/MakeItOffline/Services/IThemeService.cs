using MakeItOffline.Avalonia.Models;
using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// Service for managing application themes.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Event raised when the theme changes.
    /// </summary>
    event EventHandler<string>? ThemeChanged;

    /// <summary>
    /// Gets the list of available themes.
    /// </summary>
    IReadOnlyList<ThemeInfo> AvailableThemes { get; }

    /// <summary>
    /// Gets the currently active theme ID.
    /// </summary>
    string CurrentTheme { get; }

    /// <summary>
    /// Sets the active theme.
    /// </summary>
    /// <param name="themeName">The theme ID to activate</param>
    void SetTheme(string themeName);
}
