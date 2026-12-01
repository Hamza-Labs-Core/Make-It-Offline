using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Models.Import;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.ViewModels;

/// <summary>
/// The + Add dialog: one address as before, several addresses (one per line) added at once with a result.
/// </summary>
public class SubscriptionsViewModelTests
{
    private readonly Mock<ISubscriptionService> _service = new();
    private readonly SubscriptionsViewModel _viewModel;

    public SubscriptionsViewModelTests()
    {
        _service.Setup(s => s.GetAllChannelSubscriptionsAsync()).ReturnsAsync(Array.Empty<Channel>());
        _service.Setup(s => s.GetAllPlaylistSubscriptionsAsync()).ReturnsAsync(Array.Empty<Playlist>());
        _service.Setup(s => s.GetSubscriptionStatsAsync()).ReturnsAsync(new SubscriptionStats());
        var settings = new AppSettings();
        _viewModel = new SubscriptionsViewModel(_service.Object, new BackgroundPollingService(_service.Object, settings), settings);
    }

    [Fact]
    public async Task OneUrl_ShouldSubscribeAsBefore()
    {
        _service.Setup(s => s.SubscribeToChannelAsync("https://www.youtube.com/@one", true, VpnRoutes.Default))
            .ReturnsAsync(new Channel { Id = 1, Url = "https://www.youtube.com/@one", Name = "Loading..." });
        _viewModel.ShowAddSubscriptionDialogCommand.Execute(null);
        _viewModel.NewSubscriptionUrl = "  https://www.youtube.com/@one  ";
        _viewModel.NewSubscriptionAutoDownload = true;

        await _viewModel.AddSubscriptionCommand.ExecuteAsync(null);

        _service.Verify(s => s.SubscribeToChannelAsync("https://www.youtube.com/@one", true, VpnRoutes.Default), Times.Once);
        _service.Verify(s => s.AddManyAsync(It.IsAny<IReadOnlyList<SubscriptionCandidate>>(), It.IsAny<bool>(), It.IsAny<string?>(),
            It.IsAny<IProgress<int>?>(), It.IsAny<CancellationToken>()), Times.Never);
        _viewModel.IsAddSubscriptionDialogOpen.Should().BeFalse();
        _viewModel.HasAddResult.Should().BeFalse();
    }

    [Fact]
    public async Task OnePlaylistUrl_ShouldSubscribeToThePlaylistAndShowItsTab()
    {
        _service.Setup(s => s.SubscribeToPlaylistAsync(It.IsAny<string>(), false, It.IsAny<string?>()))
            .ReturnsAsync(new Playlist { Id = 1, Url = "u", Name = "Loading..." });
        _viewModel.ShowAddSubscriptionDialogCommand.Execute(null);
        _viewModel.NewSubscriptionUrl = "https://www.youtube.com/playlist?list=PL1\n\n";

        await _viewModel.AddSubscriptionCommand.ExecuteAsync(null);

        _service.Verify(s => s.SubscribeToPlaylistAsync("https://www.youtube.com/playlist?list=PL1", false, VpnRoutes.Default), Times.Once);
        _viewModel.ActiveTab.Should().Be("Playlists");
    }

    [Fact]
    public async Task SeveralUrls_ShouldBeAddedAtOnceAndShowWhatHappened()
    {
        IReadOnlyList<SubscriptionCandidate>? added = null;
        _service.Setup(s => s.AddManyAsync(It.IsAny<IReadOnlyList<SubscriptionCandidate>>(), true, "West",
                It.IsAny<IProgress<int>?>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<SubscriptionCandidate>, bool, string?, IProgress<int>?, CancellationToken>((c, _, _, _, _) => added = c)
            .ReturnsAsync((IReadOnlyList<SubscriptionCandidate> c, bool _, string? _, IProgress<int>? _, CancellationToken _) =>
                new AddManyResult([
                    new AddManyLine(c[0], AddOutcome.Added, "Added channel A"),
                    new AddManyLine(c[1], AddOutcome.AlreadySubscribed, "Already subscribed: B"),
                    new AddManyLine(c[2], AddOutcome.Invalid, "Not a valid URL: nonsense")
                ], false));
        _viewModel.ShowAddSubscriptionDialogCommand.Execute(null);
        _viewModel.NewSubscriptionUrl = "https://www.youtube.com/@a\r\nhttps://www.youtube.com/@b\nnonsense";
        _viewModel.NewSubscriptionAutoDownload = true;
        _viewModel.SelectedVpnRoute = "West";

        await _viewModel.AddSubscriptionCommand.ExecuteAsync(null);

        added!.Select(c => c.Url).Should().Equal("https://www.youtube.com/@a", "https://www.youtube.com/@b", "nonsense");
        _service.Verify(s => s.SubscribeToChannelAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
        _viewModel.IsAddSubscriptionDialogOpen.Should().BeTrue("the result is shown in the dialog");
        _viewModel.HasAddResult.Should().BeTrue();
        _viewModel.CanAddSubscription.Should().BeFalse();
        _viewModel.AddResultSummary.Should().Be("1 added, 1 already subscribed, 1 not a valid URL");
        _viewModel.AddResultDetails.Should().Contain("Already subscribed: B").And.Contain("Not a valid URL: nonsense");
        _viewModel.AddResultText.Should().StartWith("1 added").And.Contain("Added channel A");

        _viewModel.CloseAddSubscriptionDialogCommand.Execute(null);
        _viewModel.ShowAddSubscriptionDialogCommand.Execute(null);
        _viewModel.HasAddResult.Should().BeFalse("a new dialog starts empty");
    }

    [Fact]
    public async Task SeveralUrls_WhenAddingFails_ShouldShowWhy()
    {
        _service.Setup(s => s.AddManyAsync(It.IsAny<IReadOnlyList<SubscriptionCandidate>>(), It.IsAny<bool>(), It.IsAny<string?>(),
                It.IsAny<IProgress<int>?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database is locked"));
        _viewModel.ShowAddSubscriptionDialogCommand.Execute(null);
        _viewModel.NewSubscriptionUrl = "https://www.youtube.com/@a\nhttps://www.youtube.com/@b";

        await _viewModel.AddSubscriptionCommand.ExecuteAsync(null);

        _viewModel.AddResultSummary.Should().Contain("database is locked");
        _viewModel.HasAddResult.Should().BeTrue();
    }
}
