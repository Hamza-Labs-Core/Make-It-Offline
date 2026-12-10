using Avalonia.Input;

namespace MakeItOffline.Avalonia.Services;

/// <summary>App-wide keyboard shortcut actions handled by <c>MainWindow</c>.</summary>
public enum AppShortcutAction
{
    None,
    FocusSearch,
    OpenAddDownload,
    NavigateLibrary,
    NavigateQueue,
    NavigateSubscriptions,
    ToggleSettings,
    RefreshCurrentView,
    DismissOverlay,
    ShowShortcutsHelp
}

/// <summary>
/// Maps key gestures to app-wide actions without interfering with text editing or unrelated modifier combos.
/// Supports both Ctrl (Windows/Linux) and Cmd/Meta (macOS).
/// </summary>
public static class AppShortcutRouter
{
    public static AppShortcutAction Resolve(Key key, KeyModifiers modifiers, bool isTextInputFocused)
    {
        if (modifiers == KeyModifiers.None)
        {
            return key switch
            {
                Key.Escape => AppShortcutAction.DismissOverlay,
                Key.F5 => AppShortcutAction.RefreshCurrentView,
                Key.F1 => AppShortcutAction.ShowShortcutsHelp,
                _ => AppShortcutAction.None
            };
        }

        if (modifiers == KeyModifiers.Shift && key == Key.OemQuestion && !isTextInputFocused)
            return AppShortcutAction.ShowShortcutsHelp;

        // Only match primary modifier (Ctrl or Cmd/Meta) without Shift or Alt
        var isPrimaryOnly = modifiers is KeyModifiers.Control or KeyModifiers.Meta;
        if (!isPrimaryOnly)
            return AppShortcutAction.None;

        return key switch
        {
            Key.K or Key.F => AppShortcutAction.FocusSearch,
            Key.N or Key.D => AppShortcutAction.OpenAddDownload,
            Key.D1 or Key.NumPad1 => AppShortcutAction.NavigateLibrary,
            Key.D2 or Key.NumPad2 => AppShortcutAction.NavigateQueue,
            Key.D3 or Key.NumPad3 => AppShortcutAction.NavigateSubscriptions,
            Key.OemComma => AppShortcutAction.ToggleSettings,
            Key.R => AppShortcutAction.RefreshCurrentView,
            _ => AppShortcutAction.None
        };
    }
}
