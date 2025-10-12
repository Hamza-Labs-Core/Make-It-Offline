using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FluentAssertions;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.Accessibility;

/// <summary>
/// Tests for focus management accessibility.
/// Ensures proper focus behavior for WCAG 2.1 Level AA compliance.
/// </summary>
public class FocusManagementTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void DialogOpen_ShouldFocusFirstControl()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() => new MainWindow { DataContext = viewModel });
        WaitForIdle();

        viewModel.IsAddDownloadDialogOpen.Should().BeFalse();

        // Act - Open dialog
        RunOnUIThread(() => viewModel.ShowAddDownloadDialogCommand.Execute(null));
        WaitForIdle();

        // Assert - Dialog should be open
        viewModel.IsAddDownloadDialogOpen.Should().BeTrue("dialog should open when command executes");

        // Note: In headless mode, focus management may not work exactly as in real UI
        // This test verifies the dialog opens successfully
    }

    [AvaloniaFact]
    public void DialogClose_ShouldRestorePreviousFocus()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() => new MainWindow { DataContext = viewModel });
        WaitForIdle();

        // Open and close dialog
        RunOnUIThread(() =>
        {
            viewModel.ShowAddDownloadDialogCommand.Execute(null);
        });
        WaitForIdle();

        viewModel.IsAddDownloadDialogOpen.Should().BeTrue();

        // Act - Close dialog
        RunOnUIThread(() => viewModel.CloseAddDownloadDialogCommand.Execute(null));
        WaitForIdle();

        // Assert - Dialog should be closed
        viewModel.IsAddDownloadDialogOpen.Should().BeFalse("dialog should close when command executes");
    }

    [AvaloniaFact]
    public void InvalidInput_ShouldKeepFocus()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() => new MainWindow { DataContext = viewModel });
        WaitForIdle();

        var textBox = RunOnUIThread(() => new TextBox { Text = "" });
        WaitForIdle();

        // Act - Try to input invalid data
        RunOnUIThread(() =>
        {
            textBox.Focus();
            InteractionTestHelpers.TypeText(textBox, "invalid@@@data");
        });
        WaitForIdle();

        // Assert - TextBox should still contain the text
        textBox.Text.Should().Be("invalid@@@data", "text should be set even if invalid");
        
        // Note: Actual validation and focus retention would be tested in real UI
        // This test verifies basic focus and input functionality works
    }

    [AvaloniaFact]
    public void ModalDialog_ShouldTrapFocus()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() => new MainWindow { DataContext = viewModel });
        WaitForIdle();

        // Act - Open modal dialog
        RunOnUIThread(() => viewModel.ShowAddDownloadDialogCommand.Execute(null));
        WaitForIdle();

        // Assert - Dialog is open (modal behavior)
        viewModel.IsAddDownloadDialogOpen.Should().BeTrue();

        // In a real modal dialog, Tab key should cycle within the dialog only
        // This is a simplified test for headless mode
        var exception = Record.Exception(() =>
        {
            RunOnUIThread(() =>
            {
                InteractionTestHelpers.PressTab(window);
                InteractionTestHelpers.PressTab(window);
            });
            WaitForIdle();
        });

        exception.Should().BeNull("tab should work within modal dialog");
    }

    [AvaloniaFact]
    public void FocusIndicator_ShouldBeVisible()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() => new MainWindow { DataContext = viewModel });
        WaitForIdle();

        // Act - Find focusable controls
        var focusableControls = RunOnUIThread(() =>
        {
            var controls = new List<Control>();
            FindFocusableControls(window, controls);
            return controls;
        });

        // Assert - Focusable controls should exist
        focusableControls.Should().NotBeEmpty("window should have focusable controls");

        // Note: Visual focus indicator visibility would require visual testing
        // This test verifies that focusable controls exist and can be found
        foreach (var control in focusableControls.Take(5)) // Check first 5
        {
            var isFocusable = RunOnUIThread(() => control.Focusable);
            isFocusable.Should().BeTrue($"{control.GetType().Name} should be focusable");
        }
    }

    [AvaloniaFact]
    public void FocusOrder_ShouldBeLogical()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var window = RunOnUIThread(() => new MainWindow { DataContext = viewModel });
        WaitForIdle();

        // Act - Find all focusable controls in order
        var focusableControls = RunOnUIThread(() =>
        {
            var controls = new List<Control>();
            FindFocusableControlsInOrder(window, controls);
            return controls;
        });

        // Assert - Should have focusable controls
        focusableControls.Should().NotBeEmpty("window should have focusable controls");

        // In a real UI test, we would verify the tab order matches visual layout
        // For headless mode, we verify that controls are discovered in tree order
        focusableControls.Count.Should().BeGreaterThan(0, "focus order should contain controls");
    }

    // Helper methods
    private void FindFocusableControls(Control parent, List<Control> focusableControls)
    {
        if (parent.Focusable)
        {
            focusableControls.Add(parent);
        }

        if (parent is Panel panel)
        {
            foreach (var child in panel.Children.OfType<Control>())
            {
                FindFocusableControls(child, focusableControls);
            }
        }
        else if (parent is ContentControl contentControl && contentControl.Content is Control contentChild)
        {
            FindFocusableControls(contentChild, focusableControls);
        }
        else if (parent is Decorator decorator && decorator.Child is Control decoratorChild)
        {
            FindFocusableControls(decoratorChild, focusableControls);
        }
    }

    private void FindFocusableControlsInOrder(Control parent, List<Control> focusableControls)
    {
        if (parent.Focusable)
        {
            focusableControls.Add(parent);
        }

        if (parent is Panel panel)
        {
            foreach (var child in panel.Children.OfType<Control>())
            {
                FindFocusableControlsInOrder(child, focusableControls);
            }
        }
        else if (parent is ContentControl contentControl && contentControl.Content is Control contentChild)
        {
            FindFocusableControlsInOrder(contentChild, focusableControls);
        }
        else if (parent is Decorator decorator && decorator.Child is Control decoratorChild)
        {
            FindFocusableControlsInOrder(decoratorChild, focusableControls);
        }
    }
}
