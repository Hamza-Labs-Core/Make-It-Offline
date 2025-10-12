using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FluentAssertions;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Helpers;

/// <summary>
/// Tests for InteractionTestHelpers click functionality.
/// </summary>
public class InteractionHelpersClickTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void RaiseClickEvent_OnButton_ShouldTriggerClickEvent()
    {
        // Arrange
        var clicked = false;
        var button = RunOnUIThread(() =>
        {
            var btn = new Button();
            btn.Click += (s, e) => clicked = true;
            return btn;
        });
        WaitForIdle();

        clicked.Should().BeFalse();

        // Act - Simulate clicking the button
        InteractionTestHelpers.RaiseClickEvent(button);
        WaitForIdle();

        // Assert
        clicked.Should().BeTrue();
    }

    [AvaloniaFact]
    public void RaiseClickEvent_WithCoordinates_ShouldTriggerEvent()
    {
        // Arrange
        var clicked = false;
        var button = RunOnUIThread(() =>
        {
            var btn = new Button { Width = 100, Height = 50 };
            btn.Click += (s, e) => clicked = true;
            return btn;
        });

        WaitForIdle();

        // Act - Click at center coordinates
        InteractionTestHelpers.RaiseClickEvent(button, 50, 25);
        WaitForIdle();

        // Assert
        clicked.Should().BeTrue();
    }

    [AvaloniaFact]
    public void RaiseDoubleClickEvent_ShouldTriggerTwoClicks()
    {
        // Arrange
        var clickCount = 0;
        var button = RunOnUIThread(() =>
        {
            var btn = new Button { Width = 100, Height = 100 };
            btn.Click += (s, e) => clickCount++;
            return btn;
        });

        WaitForIdle();

        // Act
        InteractionTestHelpers.RaiseDoubleClickEvent(button);
        WaitForIdle();

        // Assert
        clickCount.Should().Be(2, "double-click should trigger two click events");
    }

    [AvaloniaFact]
    public void RaiseRightClickEvent_ShouldWorkWithoutError()
    {
        // Arrange
        var button = RunOnUIThread(() => new Button { Width = 100, Height = 100 });
        WaitForIdle();

        // Act & Assert - Should not throw
        var exception = Record.Exception(() =>
        {
            InteractionTestHelpers.RaiseRightClickEvent(button);
            WaitForIdle();
        });

        exception.Should().BeNull("right-click should execute without error in headless mode");
    }

    [AvaloniaFact]
    public void RaiseClickEvent_NullButton_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        var exception = Record.Exception(() =>
            InteractionTestHelpers.RaiseClickEvent((Button)null!));

        exception.Should().BeOfType<ArgumentNullException>();
    }

    // Helper method to create a test button with a command
    private Button CreateTestButton(System.Windows.Input.ICommand command)
    {
        return RunOnUIThread(() => new Button { Command = command });
    }
}

/// <summary>
/// Tests for InteractionTestHelpers keyboard functionality.
/// </summary>
public class InteractionHelpersKeyboardTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void TypeText_IntoTextBox_ShouldUpdateText()
    {
        // Arrange
        var textBox = RunOnUIThread(() => new TextBox());
        WaitForIdle();

        // Act
        InteractionTestHelpers.TypeText(textBox, "Hello World");
        WaitForIdle();

        // Assert
        textBox.Text.Should().Be("Hello World");
    }

    [AvaloniaFact]
    public void TypeText_EmptyString_ShouldNotThrow()
    {
        // Arrange
        var textBox = RunOnUIThread(() => new TextBox());

        // Act & Assert
        var exception = Record.Exception(() =>
            InteractionTestHelpers.TypeText(textBox, ""));

        exception.Should().BeNull();
    }

    [AvaloniaFact]
    public void PressKey_ShouldRaiseKeyEvents()
    {
        // Arrange
        var keyDownFired = false;
        var keyUpFired = false;
        var capturedKey = Key.None;

        var control = RunOnUIThread(() =>
        {
            var ctrl = new Panel();
            ctrl.KeyDown += (s, e) =>
            {
                keyDownFired = true;
                capturedKey = e.Key;
            };
            ctrl.KeyUp += (s, e) => keyUpFired = true;
            return ctrl;
        });

        WaitForIdle();

        // Act
        InteractionTestHelpers.PressKey(control, Key.A);
        WaitForIdle();

        // Assert
        keyDownFired.Should().BeTrue();
        keyUpFired.Should().BeTrue();
        capturedKey.Should().Be(Key.A);
    }

    [AvaloniaFact]
    public void PressKey_WithModifiers_ShouldIncludeModifiers()
    {
        // Arrange
        var capturedModifiers = KeyModifiers.None;

        var control = RunOnUIThread(() =>
        {
            var ctrl = new Panel();
            ctrl.KeyDown += (s, e) => capturedModifiers = e.KeyModifiers;
            return ctrl;
        });

        WaitForIdle();

        // Act
        InteractionTestHelpers.PressKey(control, Key.C, KeyModifiers.Control);
        WaitForIdle();

        // Assert
        capturedModifiers.Should().Be(KeyModifiers.Control);
    }

    [AvaloniaFact]
    public void PressEnter_ShouldRaiseEnterKey()
    {
        // Arrange
        var enterPressed = false;
        var textBox = RunOnUIThread(() =>
        {
            var tb = new TextBox();
            tb.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                    enterPressed = true;
            };
            return tb;
        });

        WaitForIdle();

        // Act
        InteractionTestHelpers.PressEnter(textBox);
        WaitForIdle();

        // Assert
        enterPressed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void PressTab_ShouldRaiseTabKey()
    {
        // Arrange
        var tabPressed = false;
        var control = RunOnUIThread(() =>
        {
            var ctrl = new Panel();
            ctrl.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Tab)
                    tabPressed = true;
            };
            return ctrl;
        });

        WaitForIdle();

        // Act
        InteractionTestHelpers.PressTab(control);
        WaitForIdle();

        // Assert
        tabPressed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void PressKeyCombo_ShouldRaiseMultipleKeys()
    {
        // Arrange
        var keysPressed = new List<Key>();
        var control = RunOnUIThread(() =>
        {
            var ctrl = new Panel();
            ctrl.KeyDown += (s, e) => keysPressed.Add(e.Key);
            return ctrl;
        });

        WaitForIdle();

        // Act - Simulate Ctrl+Shift+S
        InteractionTestHelpers.PressKeyCombo(
            control,
            new[] { Key.S },
            KeyModifiers.Control | KeyModifiers.Shift);
        WaitForIdle();

        // Assert
        keysPressed.Should().Contain(Key.S);
    }
}
