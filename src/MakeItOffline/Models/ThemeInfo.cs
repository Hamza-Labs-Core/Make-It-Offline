namespace MakeItOffline.Avalonia.Models;

/// <summary>
/// Represents metadata about an application theme.
/// </summary>
/// <param name="Id">Unique identifier for the theme (used for file names)</param>
/// <param name="DisplayName">Human-readable name displayed in UI</param>
/// <param name="Description">Brief description of the theme</param>
public record ThemeInfo(
    string Id,
    string DisplayName,
    string Description
);
