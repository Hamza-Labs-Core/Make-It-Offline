using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Data;

/// <summary>
/// Removing a channel or playlist removes its library entries only; files on disk stay.
/// </summary>
public sealed class LibraryRemovalTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly MakeItOfflineDbContext _context;
    private readonly TestDbContextFactory _factory;
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"mio-removal-{Guid.NewGuid():N}.mp4");

    public LibraryRemovalTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>().UseSqlite(_connection).Options;
        _context = new MakeItOfflineDbContext(options);
        _context.Database.EnsureCreated();
        _factory = new TestDbContextFactory(options);
        File.WriteAllBytes(_file, new byte[8]);
    }

    [Fact]
    public async Task RemoveChannel_ShouldRemoveItsEntriesButKeepFilesAndOtherChannels()
    {
        var channel = Channel("Remove me");
        var other = Channel("Keep me");
        var video = Video(channel, _file);
        var kept = Video(other, null);
        var playlist = new Playlist { Url = "https://youtube.com/playlist?list=PL", Name = "Mixed", Channel = channel, CreatedAt = DateTime.UtcNow };
        _context.Playlists.Add(playlist);
        _context.PlaylistVideos.Add(new PlaylistVideo { Playlist = playlist, Video = video, AddedAt = DateTime.UtcNow });
        _context.SubtitleFiles.Add(new SubtitleFile { Video = video, LanguageCode = "ar", FilePath = "a.vtt", Format = "vtt" });
        await _context.SaveChangesAsync();
        _context.WatchHistories.Add(new WatchHistory { VideoId = video.Id, LastWatchedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        var removed = await Removal().RemoveChannelAsync(channel.Id);

        removed.Should().Be(1);
        await using var check = _factory.CreateDbContext();
        (await check.Channels.Select(c => c.Name).ToListAsync()).Should().Equal("Keep me");
        (await check.Videos.Select(v => v.Id).ToListAsync()).Should().Equal(kept.Id);
        (await check.SubtitleFiles.CountAsync()).Should().Be(0);
        (await check.WatchHistories.CountAsync()).Should().Be(0);
        (await check.Playlists.SingleAsync()).ChannelId.Should().BeNull("the playlist stays, just without its channel");
        File.Exists(_file).Should().BeTrue("files on disk are never deleted");
    }

    [Fact]
    public async Task RemovePlaylist_ShouldKeepVideosThatBelongToAChannelOrAnotherPlaylist()
    {
        var channel = Channel("Channel");
        var channelVideo = Video(channel, _file);
        var onlyHere = Video(null, null);
        var shared = Video(null, null);
        var playlist = new Playlist { Url = "https://youtube.com/playlist?list=A", Name = "Remove me", CreatedAt = DateTime.UtcNow };
        var otherPlaylist = new Playlist { Url = "https://youtube.com/playlist?list=B", Name = "Keep me", CreatedAt = DateTime.UtcNow };
        _context.Playlists.AddRange(playlist, otherPlaylist);
        foreach (var video in new[] { channelVideo, onlyHere, shared })
            _context.PlaylistVideos.Add(new PlaylistVideo { Playlist = playlist, Video = video, AddedAt = DateTime.UtcNow });
        _context.PlaylistVideos.Add(new PlaylistVideo { Playlist = otherPlaylist, Video = shared, AddedAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        var removed = await Removal().RemovePlaylistAsync(playlist.Id);

        removed.Should().Be(1);
        await using var check = _factory.CreateDbContext();
        (await check.Playlists.Select(p => p.Name).ToListAsync()).Should().Equal("Keep me");
        (await check.Videos.Select(v => v.Id).OrderBy(id => id).ToListAsync()).Should().Equal(new[] { channelVideo.Id, shared.Id }.Order());
        (await check.PlaylistVideos.CountAsync()).Should().Be(1);
        File.Exists(_file).Should().BeTrue();
    }

    [Fact]
    public async Task RemovingSomethingAlreadyGone_ShouldDoNothing()
    {
        (await Removal().RemoveChannelAsync(999)).Should().Be(0);
        (await Removal().RemovePlaylistAsync(999)).Should().Be(0);
    }

    private LibraryRemoval Removal() => new(_factory, new Mock<ILoggerService>().Object);

    private Channel Channel(string name)
    {
        var channel = new Channel { Url = $"https://youtube.com/@{Guid.NewGuid():N}", Name = name, CreatedAt = DateTime.UtcNow };
        _context.Channels.Add(channel);
        return channel;
    }

    private Video Video(Channel? channel, string? path)
    {
        var video = new Video { Url = $"https://youtu.be/{Guid.NewGuid():N}", Title = "Video", Channel = channel, FilePath = path, CreatedAt = DateTime.UtcNow };
        _context.Videos.Add(video);
        return video;
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
        File.Delete(_file);
    }
}
