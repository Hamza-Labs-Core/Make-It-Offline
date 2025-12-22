using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;
using MakeItOffline.UI.Tests.Helpers;
using NSubstitute;
using System.Collections.ObjectModel;

namespace MakeItOffline.UI.Tests.Views;

public class QueueViewTests : AvaloniaTestBase
{
    [AvaloniaFact]
    public void QueueView_ShouldInitializeSuccessfully()
    {
        var view = RunOnUIThread(() => new QueueView());
        view.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void QueueView_ShouldContainKeyControls()
    {
        // Arrange
        var queueManager = Substitute.For<IDownloadQueueManager>();
        queueManager.QueueItems.Returns(new ObservableCollection<DownloadItem>());
        var logger = Substitute.For<ILoggerService>();
        var batchImportService = Substitute.For<IBatchImportService>();

        var viewModel = new QueueViewModel(queueManager, logger, batchImportService);

        // Act
        var view = RunOnUIThread(() => new QueueView { DataContext = viewModel });

        WaitForIdle();

        // Assert
        view.FindControl<Button>("AddUrlButton").Should().NotBeNull();
        view.FindControl<Button>("StartQueueButton").Should().NotBeNull();
        view.FindControl<ItemsControl>("QueueItemsControl").Should().NotBeNull();
    }

    [AvaloniaFact]
    public void QueueView_AddUrlDialog_ShouldBeHiddenByDefault()
    {
        // Arrange
        var queueManager = Substitute.For<IDownloadQueueManager>();
        queueManager.QueueItems.Returns(new ObservableCollection<DownloadItem>());
        var logger = Substitute.For<ILoggerService>();
        var batchImportService = Substitute.For<IBatchImportService>();

        var viewModel = new QueueViewModel(queueManager, logger, batchImportService);

        // Act
        var view = RunOnUIThread(() => new QueueView { DataContext = viewModel });

        WaitForIdle();

        // Assert
        var dialog = view.FindControl<Border>("AddUrlDialog");
        dialog.Should().NotBeNull();
        dialog!.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void QueueView_ShowAddUrlDialogCommand_ShouldShowDialog()
    {
        // Arrange
        var queueManager = Substitute.For<IDownloadQueueManager>();
        queueManager.QueueItems.Returns(new ObservableCollection<DownloadItem>());
        var logger = Substitute.For<ILoggerService>();
        var batchImportService = Substitute.For<IBatchImportService>();

        var viewModel = new QueueViewModel(queueManager, logger, batchImportService);

        // Act
        var view = RunOnUIThread(() => new QueueView { DataContext = viewModel });

        WaitForIdle();

        RunOnUIThread(() => viewModel.ShowAddUrlDialogCommand.Execute(null));
        WaitForIdle();

        // Assert
        var dialog = view.FindControl<Border>("AddUrlDialog");
        dialog.Should().NotBeNull();
        dialog!.IsVisible.Should().BeTrue();
    }
}
