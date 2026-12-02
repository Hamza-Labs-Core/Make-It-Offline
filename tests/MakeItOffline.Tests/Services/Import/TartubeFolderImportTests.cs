using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Data.Repositories;
using MakeItOffline.Avalonia.Models.Import;
using MakeItOffline.Avalonia.Services.Import;
using MakeItOffline.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MakeItOffline.Tests.Services.Import;

/// <summary>
/// A synthetic Tartube database: folders "Music" (with "Rock" inside, holding a channel) and "Science" (a channel, a
/// playlist and a loose video), the system folders "All Videos" and "Waiting Videos", and "Unsorted Videos".
/// </summary>
internal static class TartubeFolderExport
{
    public static TartubeMediaObject Video(int id, string name) => new()
    {
        Type = "video",
        DbId = id,
        Name = name,
        Source = $"https://www.youtube.com/watch?v={name.PadRight(11, '0')}",
        Vid = name.PadRight(11, '0')
    };

    public static TartubeMediaObject Container(string type, int id, string name, string source, params TartubeMediaObject[] children) => new()
    {
        Type = type,
        DbId = id,
        Name = name,
        Source = source,
        DbDict = children.ToDictionary(c => c.DbId.ToString(), c => c)
    };

    public static TartubeMediaObject Folder(int id, string name, params TartubeMediaObject[] children) => new()
    {
        Type = "folder",
        DbId = id,
        Name = name,
        DbDict = children.ToDictionary(c => c.DbId.ToString(), c => c)
    };

    public static TartubeExport Build()
    {
        var band = Container("channel", 10, "Band", "https://www.youtube.com/@band", Video(11, "bandvideo1"));
        var talks = Container("channel", 20, "Talks", "https://www.youtube.com/@talks", Video(21, "talkvideo1"));
        var lectures = Container("playlist", 30, "Lectures", "https://www.youtube.com/playlist?list=lectures", Video(31, "lecture001"));
        var top = Container("channel", 40, "TopChannel", "https://www.youtube.com/@top", Video(41, "topvideo01"));
        var root = new Dictionary<string, TartubeMediaObject>
        {
            ["1"] = Folder(1, "All Videos", Video(11, "bandvideo1")),
            ["2"] = Folder(2, "Music", Folder(3, "Rock", band)),
            ["4"] = Folder(4, "Science", talks, lectures, Video(5, "loosevideo")),
            ["6"] = Folder(6, "Waiting Videos", Video(21, "talkvideo1")),
            ["7"] = Folder(7, "Unsorted Videos", Video(8, "unsorted01")),
            ["40"] = top
        };
        return new TartubeExport { DbDict = root };
    }
}

public sealed class TartubeFolderTreeTests
{
    [Fact]
    public void Folders_ShouldKeepNestingAndOrder_AndSkipSystemFolders()
    {
        var tree = TartubeFolderTree.Build(TartubeFolderExport.Build().DbDict);

        tree.Folders.Select(f => (f.Name, f.ParentDbId, f.SortOrder)).Should().Equal(
            ("Music", null, 0),
            ("Rock", (int?)2, 0),
            ("Science", null, 1),
            ("Unsorted Videos", null, 2));
        tree.SkippedFolders.Should().BeEquivalentTo("All Videos", "Waiting Videos");
    }

    [Fact]
    public void ChannelsPlaylistsAndLooseVideos_ShouldBelongToTheirNearestFolder()
    {
        var export = TartubeFolderExport.Build();
        var tree = TartubeFolderTree.Build(export.DbDict);
        var music = export.DbDict!["2"];
        var band = music.DbDict!["3"].DbDict!["10"];
        var science = export.DbDict["4"];

        tree.FolderOf(band).Should().Be(3);
        tree.FolderOf(science.DbDict!["20"]).Should().Be(4);
        tree.FolderOf(science.DbDict["30"]).Should().Be(4);
        tree.FolderOf(export.DbDict["40"]).Should().BeNull("a channel at the top is in no folder");
        tree.FolderOfVideo(science.DbDict["5"]).Should().Be(4);
        tree.FolderOfVideo(band.DbDict!["11"]).Should().BeNull("a channel's video goes with its channel");
        tree.FolderOfVideo(export.DbDict["1"].DbDict!["11"]).Should().BeNull("system folders hold copies");
        tree.DiskParentsOf(band).Should().Equal("Music", "Rock");
        tree.DiskParentsOf(export.DbDict["40"]).Should().BeEmpty();
    }

    [Fact]
    public void OtherFixedFolders_ShouldBeImportedAndNamedForTheLog()
    {
        var root = new Dictionary<string, TartubeMediaObject>
        {
            ["1"] = new() { Type = "folder", DbId = 1, Name = "My private stuff", PrivFlag = true },
            ["2"] = new() { Type = "folder", DbId = 2, Name = "Video Clips", FixedFlag = true }
        };

        var tree = TartubeFolderTree.Build(root);

        tree.Folders.Select(f => f.Name).Should().Equal("My private stuff", "Video Clips");
        tree.FlaggedFolders.Should().Equal("My private stuff");
    }
}

public sealed class TartubeContainerFolderTests
{
    [Fact]
    public void ChannelInsideFolders_ShouldGetTheNestedPath_AndAtTheTopTheFlatOne()
    {
        var channel = new TartubeMediaObject { Type = "channel", Name = "Band" };
        var downloads = Path.Combine("D:", "tartube-data", "downloads");

        TartubeDataMapper.GetContainerFolder(channel, downloads, ["Music", "Rock"])
            .Should().Be(Path.Combine(downloads, "Music", "Rock", "Band"));
        TartubeDataMapper.GetContainerFolder(channel, downloads).Should().Be(Path.Combine(downloads, "Band"));
        TartubeDataMapper.GetContainerFolder(channel, null, ["Music"]).Should().BeNull();
    }
}

/// <summary>
/// Importing Tartube folders as library folders, into a temporary database.
/// </summary>
public sealed class TartubeFolderImportTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TestDbContextFactory _factory;
    private readonly MakeItOfflineDbContext _context;
    private readonly string _downloads = Path.Combine(Path.GetTempPath(), "tartube-folders-" + Guid.NewGuid().ToString("N"));

    public TartubeFolderImportTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>().UseSqlite(_connection).Options;
        _context = new MakeItOfflineDbContext(options);
        _context.Database.EnsureCreated();
        _factory = new TestDbContextFactory(options);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
        if (Directory.Exists(_downloads))
            Directory.Delete(_downloads, recursive: true);
    }

    private TartubeImportService Service() => new(
        _context,
        new ChannelRepository(_factory),
        new PlaylistRepository(_factory),
        new VideoRepository(_factory),
        new TartubeDataMapper());

    private async Task<ImportStatistics> ImportAsync(ImportOptions? options = null)
    {
        var result = await Service().ImportAsync(
            new TartubeExportData { Export = TartubeFolderExport.Build() },
            options ?? new ImportOptions { TartubeDownloadsPath = _downloads });
        result.Success.Should().BeTrue(result.ErrorMessage);
        return result.Data!;
    }

    private MakeItOfflineDbContext Read() => _factory.CreateDbContext();

    [Fact]
    public async Task Import_ShouldMakeLibraryFoldersAndPutChannelsPlaylistsAndVideosInThem()
    {
        var stats = await ImportAsync();

        stats.TotalFolders.Should().Be(4);
        stats.ImportedFolders.Should().Be(4);
        await using var read = Read();
        var folders = await read.Folders.AsNoTracking().ToListAsync();
        var music = folders.Single(f => f.Name == "Music");
        var rock = folders.Single(f => f.Name == "Rock");
        var science = folders.Single(f => f.Name == "Science");
        rock.ParentFolderId.Should().Be(music.Id);
        music.SortOrder.Should().BeLessThan(science.SortOrder);
        folders.Should().Contain(f => f.Name == "Unsorted Videos", "it holds real files");
        folders.Should().NotContain(f => f.Name == "All Videos" || f.Name == "Waiting Videos");

        (await read.Channels.SingleAsync(c => c.Name == "Band")).LibraryFolderId.Should().Be(rock.Id);
        (await read.Channels.SingleAsync(c => c.Name == "Talks")).LibraryFolderId.Should().Be(science.Id);
        (await read.Channels.SingleAsync(c => c.Name == "TopChannel")).LibraryFolderId.Should().BeNull();
        (await read.Playlists.SingleAsync()).LibraryFolderId.Should().Be(science.Id);
        (await read.Videos.SingleAsync(v => v.Title == "loosevideo")).FolderId.Should().Be(science.Id);
        (await read.Videos.SingleAsync(v => v.Title == "unsorted01")).FolderId.Should().Be(folders.Single(f => f.Name == "Unsorted Videos").Id);
        (await read.Videos.SingleAsync(v => v.Title == "bandvideo1")).FolderId.Should().BeNull("it shows through its channel");
        stats.ItemsPutInFolders.Should().Be(5);
    }

    [Fact]
    public async Task Import_ShouldNeverTurnOnAutoDelete()
    {
        await ImportAsync();

        await using var read = Read();
        (await read.Channels.CountAsync(c => c.AutoDelete || c.AutoDeleteOlderThanDays != null)).Should().Be(0);
        (await read.Playlists.CountAsync(p => p.AutoDelete || p.AutoDeleteOlderThanDays != null)).Should().Be(0);
        (await read.Folders.CountAsync(f => f.AutoDelete || f.AutoDeleteOlderThanDays != null)).Should().Be(0);
        (await read.Channels.CountAsync()).Should().BeGreaterThan(0);
        (await read.Folders.CountAsync()).Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Import_ShouldStoreTheNestedDiskFolderOfAChannelInsideAFolder()
    {
        await ImportAsync();

        await using var read = Read();
        (await read.Channels.SingleAsync(c => c.Name == "Band")).DownloadFolder.Should().Be(Path.Combine(_downloads, "Music", "Rock", "Band"));
        (await read.Channels.SingleAsync(c => c.Name == "TopChannel")).DownloadFolder.Should().Be(Path.Combine(_downloads, "TopChannel"));
        (await read.Playlists.SingleAsync()).DownloadFolder.Should().Be(Path.Combine(_downloads, "Science", "Lectures"));
    }

    [Fact]
    public async Task ImportingAgain_ShouldMakeNoNewFolder_AndKeepAFolderTheUserChose()
    {
        await ImportAsync();
        await using (var change = Read())
        {
            var mine = new MakeItOffline.Avalonia.Models.Data.Folder { Name = "Mine" };
            change.Folders.Add(mine);
            await change.SaveChangesAsync();
            var band = await change.Channels.SingleAsync(c => c.Name == "Band");
            band.LibraryFolderId = mine.Id;
            await change.SaveChangesAsync();
        }

        var again = await ImportAsync();

        again.ImportedFolders.Should().Be(0);
        again.SkippedFolders.Should().Be(4);
        await using var read = Read();
        (await read.Folders.CountAsync()).Should().Be(5);
        (await read.Channels.SingleAsync(c => c.Name == "Band")).LibraryFolderId
            .Should().Be((await read.Folders.SingleAsync(f => f.Name == "Mine")).Id);
    }

    [Fact]
    public async Task FoldersOptionOff_ShouldMakeNoFolders()
    {
        var stats = await ImportAsync(new ImportOptions { TartubeDownloadsPath = _downloads, ImportFolders = false });

        stats.ImportedFolders.Should().Be(0);
        await using var read = Read();
        (await read.Folders.CountAsync()).Should().Be(0);
        (await read.Channels.CountAsync(c => c.LibraryFolderId != null)).Should().Be(0);
        (await read.Channels.SingleAsync(c => c.Name == "Band")).DownloadFolder
            .Should().Be(Path.Combine(_downloads, "Music", "Rock", "Band"), "where the files are does not depend on the option");
    }

    [Fact]
    public async Task Preview_ShouldCountTheFolders()
    {
        var stats = await Service().GetStatisticsAsync(
            new TartubeExportData { Export = TartubeFolderExport.Build() },
            new ImportOptions { TartubeDownloadsPath = _downloads });

        stats.TotalFolders.Should().Be(4);
    }
}
