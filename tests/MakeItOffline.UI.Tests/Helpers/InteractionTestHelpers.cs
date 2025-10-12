using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace MakeItOffline.UI.Tests.Helpers;

/// <summary>
/// Helper methods for simulating user interactions in UI tests.
/// All methods must be called from the UI thread or will invoke on UI thread automatically.
/// </summary>
public static class InteractionTestHelpers
{
    #region Click Interactions

    /// <summary>
    /// Simulates a button click by raising the Click event.
    /// This is the simplest and most reliable way to test button clicks.
    /// </summary>
    /// <param name="button">The button to click</param>
    public static void RaiseClickEvent(Button button)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (button == null)
                throw new ArgumentNullException(nameof(button));

            // Invoke the Click event handler directly
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
    }

    /// <summary>
    /// Simulates a mouse click at specific coordinates within a control.
    /// Useful for testing click positions within a control's bounds.
    /// For testing purposes, this raises the same Click event as RaiseClickEvent(Button).
    /// </summary>
    /// <param name="control">The control to click</param>
    /// <param name="x">X coordinate relative to control (currently ignored in headless tests)</param>
    /// <param name="y">Y coordinate relative to control (currently ignored in headless tests)</param>
    public static void RaiseClickEvent(Control control, double x, double y)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));

            // For buttons, use the simpler Click event
            if (control is Button btn)
            {
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            else
            {
                // For other controls, raise a generic click event
                control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
        });
    }

    /// <summary>
    /// Simulates a double-click on a control.
    /// For testing purposes, raises two Click events in sequence.
    /// </summary>
    /// <param name="control">The control to double-click</param>
    public static void RaiseDoubleClickEvent(Control control)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));

            // Simulate two consecutive clicks
            if (control is Button btn)
            {
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            else
            {
                control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
        });
    }

    /// <summary>
    /// Simulates a right-click (context menu trigger) on a control.
    /// For testing purposes, since we can't easily create pointer events in headless mode,
    /// this just validates the control exists. Real context menu testing should be done
    /// through the control's ContextMenu property directly.
    /// </summary>
    /// <param name="control">The control to right-click</param>
    public static void RaiseRightClickEvent(Control control)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));

            // In headless testing, we can't easily simulate pointer events with specific buttons
            // This method is provided for API completeness but delegates to regular click
            // For actual context menu testing, use the control's ContextMenu property directly
            if (control is Button btn)
            {
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            else
            {
                control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
        });
    }

    #endregion

    #region Keyboard Interactions

    /// <summary>
    /// Simulates typing text into a TextBox control.
    /// Updates the Text property directly which is the most reliable approach in headless testing.
    /// </summary>
    /// <param name="textBox">The TextBox to type into</param>
    /// <param name="text">The text to type</param>
    public static void TypeText(TextBox textBox, string text)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (textBox == null)
                throw new ArgumentNullException(nameof(textBox));

            if (string.IsNullOrEmpty(text))
                return;

            // Focus the textbox first
            textBox.Focus();

            // Set the text directly (most reliable in headless mode)
            textBox.Text = text;

            // Raise PropertyChanged to ensure bindings update
            textBox.RaiseEvent(new RoutedEventArgs(TextBox.TextChangedEvent));
        });
    }

    /// <summary>
    /// Simulates pressing a single key on a control.
    /// Raises KeyDown and KeyUp events.
    /// </summary>
    /// <param name="control">The control to send the key press to</param>
    /// <param name="key">The key to press</param>
    /// <param name="modifiers">Optional key modifiers (Ctrl, Shift, Alt)</param>
    public static void PressKey(Control control, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));

            control.Focus();

            // Key down
            var keyDownArgs = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = key,
                KeyModifiers = modifiers,
                Source = control
            };
            control.RaiseEvent(keyDownArgs);

            // Key up
            var keyUpArgs = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyUpEvent,
                Key = key,
                KeyModifiers = modifiers,
                Source = control
            };
            control.RaiseEvent(keyUpArgs);
        });
    }

    /// <summary>
    /// Simulates pressing a key combination (e.g., Ctrl+C, Ctrl+Shift+S).
    /// </summary>
    /// <param name="control">The control to send the key combo to</param>
    /// <param name="keys">The keys to press (in order)</param>
    /// <param name="modifiers">The modifier keys (Ctrl, Shift, Alt)</param>
    public static void PressKeyCombo(Control control, Key[] keys, KeyModifiers modifiers)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));
            if (keys == null || keys.Length == 0)
                throw new ArgumentException("At least one key must be specified", nameof(keys));

            control.Focus();

            // Press all keys with modifiers
            foreach (var key in keys)
            {
                PressKey(control, key, modifiers);
            }
        });
    }

    /// <summary>
    /// Simulates pressing Enter in a TextBox (typically to submit a form).
    /// </summary>
    /// <param name="textBox">The TextBox to press Enter in</param>
    public static void PressEnter(TextBox textBox)
    {
        PressKey(textBox, Key.Enter);
    }

    /// <summary>
    /// Simulates pressing Tab to navigate to the next control.
    /// </summary>
    /// <param name="control">The control to tab from</param>
    public static void PressTab(Control control)
    {
        PressKey(control, Key.Tab);
    }

    /// <summary>
    /// Simulates pressing Escape (typically to cancel/close dialogs).
    /// </summary>
    /// <param name="control">The control to send Escape to</param>
    public static void PressEscape(Control control)
    {
        PressKey(control, Key.Escape);
    }

    #endregion

    // NOTE: Drag-drop helpers will be added in Task B-6
}
