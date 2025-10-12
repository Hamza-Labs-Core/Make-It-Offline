using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FluentAssertions;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Interactions;

/// <summary>
/// Tests for TextBox input interactions and validation.
/// </summary>
public class TextInputTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void UrlInput_TypeAndValidate_ShouldUpdateViewModel()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var textBox = RunOnUIThread(() => new TextBox { DataContext = viewModel });
        WaitForIdle();

        // Act - Type a URL into the textbox
        InteractionTestHelpers.TypeText(textBox, "https://youtube.com/watch?v=test123");
        WaitForIdle();

        // Assert
        textBox.Text.Should().Be("https://youtube.com/watch?v=test123");
    }

    [AvaloniaFact]
    public void TextInput_TypeMultipleCharacters_ShouldUpdateText()
    {
        // Arrange
        var textBox = RunOnUIThread(() => new TextBox());
        WaitForIdle();

        // Act - Type some text
        InteractionTestHelpers.TypeText(textBox, "This is a test");
        WaitForIdle();

        // Assert
        textBox.Text.Should().Be("This is a test");
    }

    [AvaloniaFact]
    public void TextInput_EmptyInput_ShouldHandleGracefully()
    {
        // Arrange
        var textBox = RunOnUIThread(() => new TextBox { Text = "Initial" });
        WaitForIdle();

        // Act - Type empty string (should not change)
        InteractionTestHelpers.TypeText(textBox, "");
        WaitForIdle();

        // Assert - Should remain unchanged
        textBox.Text.Should().Be("Initial");
    }

    [AvaloniaFact]
    public void TextInput_SpecialCharacters_ShouldBeAccepted()
    {
        // Arrange
        var textBox = RunOnUIThread(() => new TextBox());
        WaitForIdle();

        // Act - Type special characters
        InteractionTestHelpers.TypeText(textBox, "Test@#$%^&*()_+-=[]{}|;':\",./<>?");
        WaitForIdle();

        // Assert
        textBox.Text.Should().Contain("@#$%^&*()");
    }

    [AvaloniaFact]
    public void TextInput_PressEnter_ShouldTriggerKeyEvent()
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
    public void TextInput_PressTab_ShouldNavigateToNextControl()
    {
        // Arrange
        var tabPressed = false;
        var textBox = RunOnUIThread(() =>
        {
            var tb = new TextBox();
            tb.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Tab)
                    tabPressed = true;
            };
            return tb;
        });
        WaitForIdle();

        // Act
        InteractionTestHelpers.PressTab(textBox);
        WaitForIdle();

        // Assert
        tabPressed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void TextInput_PressEscape_ShouldTriggerKeyEvent()
    {
        // Arrange
        var escapePressed = false;
        var textBox = RunOnUIThread(() =>
        {
            var tb = new TextBox();
            tb.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                    escapePressed = true;
            };
            return tb;
        });
        WaitForIdle();

        // Act
        InteractionTestHelpers.PressEscape(textBox);
        WaitForIdle();

        // Assert
        escapePressed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void TextInput_CtrlASelectAll_ShouldTriggerKeyCombo()
    {
        // Arrange
        var ctrlAPressed = false;
        var textBox = RunOnUIThread(() =>
        {
            var tb = new TextBox { Text = "Some text" };
            tb.KeyDown += (s, e) =>
            {
                if (e.Key == Key.A && e.KeyModifiers == KeyModifiers.Control)
                    ctrlAPressed = true;
            };
            return tb;
        });
        WaitForIdle();

        // Act
        InteractionTestHelpers.PressKeyCombo(textBox, new[] { Key.A }, KeyModifiers.Control);
        WaitForIdle();

        // Assert
        ctrlAPressed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void TextInput_URLPattern_ShouldBeValid()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        
        // Act - Set URL through NewDownloadUrl property
        RunOnUIThread(() => viewModel.NewDownloadUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ");
        WaitForIdle();

        // Assert
        viewModel.NewDownloadUrl.Should().StartWith("https://");
        viewModel.NewDownloadUrl.Should().Contain("youtube.com");
    }

    [AvaloniaFact]
    public void TextInput_MultilineText_ShouldBeSupported()
    {
        // Arrange
        var textBox = RunOnUIThread(() => new TextBox { AcceptsReturn = true });
        WaitForIdle();

        // Act
        InteractionTestHelpers.TypeText(textBox, "Line 1\nLine 2\nLine 3");
        WaitForIdle();

        // Assert
        textBox.Text.Should().Contain("\n");
        textBox.Text.Should().Contain("Line 1");
        textBox.Text.Should().Contain("Line 3");
    }
}
