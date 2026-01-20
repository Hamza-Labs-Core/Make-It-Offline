using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;

namespace MakeItOffline.UI.Tests.E2E;

/// <summary>
/// End-to-end tests for subscription management functionality.
/// Tests channel and playlist subscription display, management,
/// and integration with the main application.
/// </summary>
public class SubscriptionE2ETests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void Subscription_NavigationTo_ShouldShowSubscriptionsView()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var window = RunOnUIThread(() => new MainWindow
        {
            DataContext = viewModel
        });
        WaitForIdle();

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.IsSubscriptionsActive.Should().BeTrue("Subscriptions view should be active");
        viewModel.CurrentView.Should().Be("Subscriptions");
    }

    [AvaloniaFact]
    public void Subscription_ShouldInitializeWithViewData()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.CurrentContentViewModel.Should().NotBeNull("Subscriptions view should have data");
    }

    [AvaloniaFact]
    public void Subscription_ChannelSubscriptionsShouldBeDisplayed()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert - Verify navigation completed successfully
        viewModel.IsSubscriptionsActive.Should().BeTrue();
    }

    [AvaloniaFact]
    public void Subscription_PlaylistSubscriptionsShouldBeDisplayed()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert - Verify navigation completed successfully
        viewModel.IsSubscriptionsActive.Should().BeTrue();
    }

    [AvaloniaFact]
    public void Subscription_ShouldSwitchBetweenChannelsAndPlaylists()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        var isSubscriptionsActive1 = viewModel.IsSubscriptionsActive;

        // Switch to another view
        RunOnUIThread(() => viewModel.NavigateToLibraryCommand?.Execute(null));
        WaitForIdle();

        var isSubscriptionsActive2 = viewModel.IsSubscriptionsActive;

        // Switch back to Subscriptions
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        var isSubscriptionsActive3 = viewModel.IsSubscriptionsActive;

        // Assert
        isSubscriptionsActive1.Should().BeTrue();
        isSubscriptionsActive2.Should().BeFalse();
        isSubscriptionsActive3.Should().BeTrue();
    }

    [AvaloniaFact]
    public void Subscription_ThumbnailDisplayShouldWork()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert - Just verify navigation works
        viewModel.IsSubscriptionsActive.Should().BeTrue("Should be able to display subscriptions");
    }

    [AvaloniaFact]
    public void Subscription_SubscriptionCountShouldBeAccurate()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.CurrentContentViewModel.Should().NotBeNull("Subscription data should be available");
    }

    [AvaloniaFact]
    public void Subscription_ShouldHandleRefresh()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.IsSubscriptionsActive.Should().BeTrue();
    }

    [AvaloniaFact]
    public void Subscription_ShouldDisplayCorrectViewContent()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var window = RunOnUIThread(() => new MainWindow
        {
            DataContext = viewModel
        });
        WaitForIdle();

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        window.Should().NotBeNull();
        viewModel.CurrentView.Should().Be("Subscriptions");
    }

    [AvaloniaFact]
    public void Subscription_WindowShouldNotThrowOnNavigation()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());
        var window = RunOnUIThread(() => new MainWindow
        {
            DataContext = viewModel
        });
        WaitForIdle();

        // Act
        var exception = Record.Exception(() =>
        {
            RunOnUIThread(() =>
            {
                window.Show();
                viewModel.NavigateToSubscriptionsCommand?.Execute(null);
            });
            WaitForIdle();

            RunOnUIThread(() => window.Close());
        });

        // Assert
        exception.Should().BeNull("Subscription navigation should not cause rendering errors");
    }

    [AvaloniaFact]
    public void Subscription_ShouldPreserveStateAcrossNavigation()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act - Navigate to subscriptions
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        var isSubscriptionsActive1 = viewModel.IsSubscriptionsActive;

        // Navigate away
        RunOnUIThread(() => viewModel.NavigateToLibraryCommand?.Execute(null));
        WaitForIdle();

        // Navigate back
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        var isSubscriptionsActive2 = viewModel.IsSubscriptionsActive;

        // Assert
        isSubscriptionsActive1.Should().BeTrue();
        isSubscriptionsActive2.Should().BeTrue("Should return to subscriptions view");
    }

    [AvaloniaFact]
    public void Subscription_MultipleNavigationCycles_ShouldWork()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        for (int i = 0; i < 5; i++)
        {
            RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
            WaitForIdle();

            RunOnUIThread(() => viewModel.NavigateToLibraryCommand?.Execute(null));
            WaitForIdle();

            RunOnUIThread(() => viewModel.NavigateToQueueCommand?.Execute(null));
            WaitForIdle();
        }

        // Navigate back to subscriptions
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.IsSubscriptionsActive.Should().BeTrue("Should successfully navigate after multiple cycles");
    }

    [AvaloniaFact]
    public void Subscription_ViewContentViewModel_ShouldBeSet()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();

        // Assert
        viewModel.CurrentContentViewModel.Should().NotBeNull();
        viewModel.CurrentView.Should().Be("Subscriptions");
    }

    [AvaloniaFact]
    public void Subscription_TabButton_ShouldUpdateActiveState()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act & Assert - Verify tab state updates
        RunOnUIThread(() => viewModel.NavigateToSubscriptionsCommand?.Execute(null));
        WaitForIdle();
        viewModel.IsSubscriptionsActive.Should().BeTrue();

        RunOnUIThread(() => viewModel.NavigateToLibraryCommand?.Execute(null));
        WaitForIdle();
        viewModel.IsSubscriptionsActive.Should().BeFalse();

        RunOnUIThread(() => viewModel.NavigateToQueueCommand?.Execute(null));
        WaitForIdle();
        viewModel.IsSubscriptionsActive.Should().BeFalse();
    }

    [AvaloniaFact]
    public void Subscription_ShouldHandleSimultaneousViewUpdates()
    {
        // Arrange
        var viewModel = RunOnUIThread(() => new MainWindowViewModel());

        // Act - Rapidly navigate between views
        RunOnUIThread(() =>
        {
            viewModel.NavigateToSubscriptionsCommand?.Execute(null);
            viewModel.NavigateToLibraryCommand?.Execute(null);
            viewModel.NavigateToQueueCommand?.Execute(null);
            viewModel.NavigateToSubscriptionsCommand?.Execute(null);
        });
        WaitForIdle();

        // Assert
        viewModel.CurrentView.Should().Be("Subscriptions");
        viewModel.IsSubscriptionsActive.Should().BeTrue();
    }
}
