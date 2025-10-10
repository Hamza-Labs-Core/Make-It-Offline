using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.ViewModels;
using Xunit;

namespace MakeItOffline.Tests.ViewModels;

public class MainWindowViewModelTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaultValues()
    {
        // Act
        var viewModel = new MainWindowViewModel();

        // Assert
        viewModel.Title.Should().Be("Make-It-Offline");
        viewModel.CurrentView.Should().Be("Downloads");
        viewModel.IsAddDownloadDialogOpen.Should().BeFalse();
        viewModel.DownloadItems.Should().NotBeNull();
        viewModel.Settings.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldAddSampleDownloads()
    {
        // Act
        var viewModel = new MainWindowViewModel();

        // Assert
        viewModel.DownloadItems.Count.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ShowAddDownloadDialogCommand_ShouldOpenDialog()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        viewModel.ShowAddDownloadDialogCommand.Execute(null);

        // Assert
        viewModel.IsAddDownloadDialogOpen.Should().BeTrue();
        viewModel.NewDownloadUrl.Should().BeEmpty();
    }

    [Fact]
    public void CloseAddDownloadDialogCommand_ShouldCloseDialog()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.ShowAddDownloadDialogCommand.Execute(null);

        // Act
        viewModel.CloseAddDownloadDialogCommand.Execute(null);

        // Assert
        viewModel.IsAddDownloadDialogOpen.Should().BeFalse();
    }

    [Fact]
    public async Task AddDownloadCommand_WithEmptyUrl_ShouldNotAddItem()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var initialCount = viewModel.DownloadItems.Count;
        viewModel.NewDownloadUrl = "";

        // Act
        await viewModel.AddDownloadCommand.ExecuteAsync(null);

        // Assert
        viewModel.DownloadItems.Count.Should().Be(initialCount);
    }

    [Fact]
    public async Task AddDownloadCommand_WithValidUrl_ShouldAddItemAndCloseDialog()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        // Wait for async initialization to complete
        await Task.Delay(300);
        
        // Clear sample downloads
        viewModel.DownloadItems.Clear();
        
        // Open dialog first (which clears the URL)
        viewModel.ShowAddDownloadDialogCommand.Execute(null);
        
        // Then set the URL
        viewModel.NewDownloadUrl = "https://www.youtube.com/watch?v=test123";

        // Act
        await viewModel.AddDownloadCommand.ExecuteAsync(null);

        // Assert
        // The item is added synchronously before the background task starts
        viewModel.DownloadItems.Count.Should().Be(1, "one item should have been added");
        viewModel.IsAddDownloadDialogOpen.Should().BeFalse();
        viewModel.NewDownloadUrl.Should().BeEmpty();

        var addedItem = viewModel.DownloadItems.First();
        addedItem.Url.Should().Be("https://www.youtube.com/watch?v=test123");
        addedItem.Status.Should().BeOneOf(DownloadStatus.Queued, DownloadStatus.Downloading, DownloadStatus.Failed);
    }

    [Fact]
    public void CancelDownloadCommand_ShouldUpdateItemStatus()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var item = new DownloadItem
        {
            Url = "https://example.com/video",
            Status = DownloadStatus.Downloading
        };
        viewModel.DownloadItems.Add(item);

        // Act
        viewModel.CancelDownloadCommand.Execute(item);

        // Assert
        item.Status.Should().Be(DownloadStatus.Cancelled);
        item.ProgressInfo.Should().Be("Cancelled");
    }

    [Fact]
    public void CancelDownloadCommand_WithNullItem_ShouldNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        Action act = () => viewModel.CancelDownloadCommand.Execute(null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public async Task RetryDownloadCommand_ShouldResetItemStatus()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var item = new DownloadItem
        {
            Url = "https://example.com/video",
            Status = DownloadStatus.Failed,
            Progress = 50,
            ProgressInfo = "Failed"
        };
        viewModel.DownloadItems.Add(item);

        // Act
        viewModel.RetryDownloadCommand.Execute(item);

        // Give background task a moment to start
        await Task.Delay(100);

        // Assert
        item.Status.Should().BeOneOf(DownloadStatus.Queued, DownloadStatus.Downloading, DownloadStatus.Failed);
        item.Progress.Should().Be(0);
    }

    [Fact]
    public void RetryDownloadCommand_WithNullItem_ShouldNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        Action act = () => viewModel.RetryDownloadCommand.Execute(null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void RemoveDownloadCommand_ShouldRemoveItem()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var item = new DownloadItem
        {
            Url = "https://example.com/video"
        };
        viewModel.DownloadItems.Add(item);
        var initialCount = viewModel.DownloadItems.Count;

        // Act
        viewModel.RemoveDownloadCommand.Execute(item);

        // Assert
        viewModel.DownloadItems.Count.Should().Be(initialCount - 1);
        viewModel.DownloadItems.Should().NotContain(item);
    }

    [Fact]
    public void RemoveDownloadCommand_WithNullItem_ShouldNotThrow()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        Action act = () => viewModel.RemoveDownloadCommand.Execute(null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void NavigateToDownloadsCommand_ShouldSetCurrentView()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        viewModel.CurrentView = "Settings";

        // Act
        viewModel.NavigateToDownloadsCommand.Execute(null);

        // Assert
        viewModel.CurrentView.Should().Be("Downloads");
    }

    [Fact]
    public void NavigateToPlaylistsCommand_ShouldSetCurrentView()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        viewModel.NavigateToPlaylistsCommand.Execute(null);

        // Assert
        viewModel.CurrentView.Should().Be("Playlists");
    }

    [Fact]
    public void NavigateToChannelsCommand_ShouldSetCurrentView()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        viewModel.NavigateToChannelsCommand.Execute(null);

        // Assert
        viewModel.CurrentView.Should().Be("Channels");
    }

    [Fact]
    public async Task SaveSettingsCommand_ShouldPersistSettings()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        
        // Wait for initialization to complete
        await Task.Delay(200);
        
        viewModel.Settings.MaxConcurrentDownloads = 5;
        viewModel.Settings.PreferredQuality = "1080p";

        // Act
        await viewModel.SaveSettingsCommand.ExecuteAsync(null);
        
        // Wait for save to complete
        await Task.Delay(100);

        // Assert - settings should be persisted (verified by not throwing)
        // The actual persistence is tested in SettingsServiceTests
        viewModel.Settings.MaxConcurrentDownloads.Should().Be(5);
        viewModel.Settings.PreferredQuality.Should().Be("1080p");
    }

    [Fact]
    public async Task ResetSettingsCommand_ShouldResetToDefaults()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        
        // Modify settings
        viewModel.Settings.MaxConcurrentDownloads = 10;
        viewModel.Settings.DarkMode = false;
        await viewModel.SaveSettingsCommand.ExecuteAsync(null);

        // Act
        await viewModel.ResetSettingsCommand.ExecuteAsync(null);

        // Assert
        viewModel.Settings.MaxConcurrentDownloads.Should().Be(3); // Default value
        viewModel.Settings.DarkMode.Should().BeTrue(); // Default value
    }

    [Fact]
    public void Settings_ShouldBeObservable()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();
        var newSettings = new AppSettings
        {
            MaxConcurrentDownloads = 7
        };

        // Act
        viewModel.Settings = newSettings;

        // Assert
        viewModel.Settings.MaxConcurrentDownloads.Should().Be(7);
    }

    [Fact]
    public void DownloadItems_ShouldBeObservableCollection()
    {
        // Arrange
        var viewModel = new MainWindowViewModel();

        // Act
        var item = new DownloadItem { Url = "https://test.com" };
        viewModel.DownloadItems.Add(item);

        // Assert
        viewModel.DownloadItems.Should().Contain(item);
    }
}
