using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Models;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Xunit;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// Which videos auto-delete takes: only those of a channel, playlist or library folder with auto-delete on, after the
/// longest number of days of the ones that contain it.
/// </summary>
public sealed class AutoDeleteRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    private readonly AppSettings _settings = new() { AutoDeleteOlderThanDays = 30 };

    private static Video Downloaded(int id, int daysAgo) => new()
    {
        Id = id,
        Url = $"https://www.youtube.com/watch?v=rules{id:D6}",
        Title = $"Video {id}",
        FilePath = $"video{id}.mp4",
        Status = DownloadStatus.Complete,
        DownloadedAt = Now.AddDays(-daysAgo),
        CreatedAt = Now.AddDays(-daysAgo)
    };

    private static AutoDeleteItem Channel(int id, int? days = null) => new(AutoDeleteItemKind.Channel, id, $"Channel {id}", days);

    private static AutoDeleteItem Playlist(int id, int? days = null) => new(AutoDeleteItemKind.Playlist, id, $"Playlist {id}", days);

    private static AutoDeleteItem Folder(int id, int? days = null) => new(AutoDeleteItemKind.Folder, id, $"Folder {id}", days);

    private static VideoPlace InChannel(int channelId) => new(channelId, [], []);

    private IReadOnlyList<AutoDeleteMatch> Select(AutoDeleteRules rules, params (Video Video, VideoPlace Place)[] videos) =>
        AutoDeleteService.SelectCandidates(videos, new HashSet<int>(), rules, Now);

    [Fact]
    public void WithoutAnItemThatHasAutoDeleteOn_NothingShouldBeTaken()
    {
        var rules = AutoDeleteRules.From(_settings, []);

        Select(rules, (Downloaded(1, 1000), InChannel(1))).Should().BeEmpty();
    }

    [Fact]
    public void OnlyVideosOfAnItemWithAutoDeleteOn_ShouldBeTaken_AfterTheDefaultDays()
    {
        var rules = AutoDeleteRules.From(_settings, [Channel(1)]);

        var taken = Select(rules,
            (Downloaded(1, 31), InChannel(1)),
            (Downloaded(2, 29), InChannel(1)),
            (Downloaded(3, 400), InChannel(2)),
            (Downloaded(4, 400), new VideoPlace(null, [], [])));

        taken.Select(m => m.Video.Id).Should().Equal(1);
        taken.Single().Item.Should().Be(Channel(1));
        taken.Single().Days.Should().Be(30, "an item without its own days uses the Settings default");
    }

    [Fact]
    public void AnItemsOwnDays_ShouldOverrideTheDefault()
    {
        var rules = AutoDeleteRules.From(_settings, [Channel(1, days: 7)]);

        Select(rules, (Downloaded(1, 8), InChannel(1)), (Downloaded(2, 6), InChannel(1)))
            .Select(m => m.Video.Id).Should().Equal(1);
    }

    [Fact]
    public void WhenSeveralItemsContainAVideo_TheLongestDaysShouldDecide()
    {
        var rules = AutoDeleteRules.From(_settings, [Channel(1, days: 10), Folder(5, days: 100), Playlist(9)]);
        var place = new VideoPlace(1, [9], [5]);

        Select(rules, (Downloaded(1, 50), place)).Should().BeEmpty("the folder keeps it for 100 days");

        var taken = Select(rules, (Downloaded(2, 150), place)).Single();
        taken.Item.Should().Be(Folder(5, days: 100));
        taken.Days.Should().Be(100);
    }

    [Fact]
    public void AFolder_ShouldContainItsVideosDirectlyOrThroughItsChannelsAndPlaylists()
    {
        var rules = AutoDeleteRules.From(_settings, [Folder(5)]);

        // VideoPlace.FolderIds holds the video's own folder and the folders of its channel and playlists
        var taken = Select(rules,
            (Downloaded(1, 100), new VideoPlace(null, [], [5])),
            (Downloaded(2, 100), new VideoPlace(3, [], [5])),
            (Downloaded(3, 100), new VideoPlace(null, [8], [5])),
            (Downloaded(4, 100), new VideoPlace(3, [8], [6])));

        taken.Select(m => m.Video.Id).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void TheProtections_ShouldStillHold()
    {
        var rules = AutoDeleteRules.From(_settings, [Channel(1)]);
        var archived = Downloaded(1, 100);
        archived.IsArchived = true;
        var favourite = Downloaded(2, 100);
        favourite.IsFavorite = true;
        var plain = Downloaded(3, 100);
        var removed = Downloaded(4, 100);
        removed.FileRemovedAt = Now.AddDays(-50);
        var failed = Downloaded(5, 100);
        failed.Status = DownloadStatus.Failed;
        var noFile = Downloaded(6, 100);
        noFile.FilePath = null;
        var videos = new[] { archived, favourite, plain, removed, failed, noFile }.Select(v => (v, InChannel(1))).ToArray();

        Select(rules, videos).Select(m => m.Video.Id).Should().Equal(3);

        _settings.AutoDeleteKeepFavorites = false;
        Select(AutoDeleteRules.From(_settings, [Channel(1)]), videos).Select(m => m.Video.Id).Should().BeEquivalentTo([2, 3],
            "favourites go only when Keep favourites is off; archived videos never do");
    }

    [Fact]
    public void OnlyWatched_ShouldTakeOnlyWatchedVideos()
    {
        _settings.AutoDeleteOnlyWatched = true;
        var rules = AutoDeleteRules.From(_settings, [Channel(1)]);

        AutoDeleteService.SelectCandidates([(Downloaded(1, 100), InChannel(1)), (Downloaded(2, 100), InChannel(1))],
                new HashSet<int> { 2 }, rules, Now)
            .Select(m => m.Video.Id).Should().Equal(2);
    }

    [Fact]
    public void With_ShouldAddAnItemOrReplaceItsDays()
    {
        var rules = AutoDeleteRules.From(_settings, [Channel(1, days: 5)]);

        var more = rules.With(Channel(1, days: 50)).With(Folder(2));

        more.Items.Should().BeEquivalentTo([Channel(1, days: 50), Folder(2)]);
        rules.Items.Should().Equal(new[] { Channel(1, days: 5) }, "the rules it came from do not change");
    }

    [Fact]
    public void AutoDelete_ShouldBeOffInNewSettings()
    {
        new AppSettings().AutoDeleteEnabled.Should().BeFalse();
    }
}
