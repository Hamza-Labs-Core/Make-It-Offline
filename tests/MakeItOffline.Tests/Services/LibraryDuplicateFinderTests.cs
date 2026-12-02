using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using DownloadStatus = MakeItOffline.Avalonia.Models.Data.DownloadStatus;

namespace MakeItOffline.Tests.Services;

public sealed class LibraryDuplicateFinderTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TestDbContextFactory _factory;
    private readonly Mock<IHashService> _hashes = new();
    private readonly LibraryDuplicateFinder _finder;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"dupes-{Guid.NewGuid():N}");

    public LibraryDuplicateFinderTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<MakeItOfflineDbContext>().UseSqlite(_connection).Options;
        using (var context = new MakeItOfflineDbContext(options))
            context.Database.EnsureCreated();
        _factory = new TestDbContextFactory(options);
        Directory.CreateDirectory(_folder);
        _hashes.Setup(h => h.CalculateSha256Async(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, CancellationToken>((path, _) => Task.FromResult<string?>("hash-of-" + System.IO.File.ReadAllText(path)));
        _finder = new LibraryDuplicateFinder(_factory, _hashes.Object, Mock.Of<ILoggerService>());
    }

    public void Dispose()
    {
        _connection.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private string MakeFile(string name, string content)
    {
        var path = Path.Combine(_folder, name);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    private async Task<Video> AddAsync(string url, string title, string? file = null, string? hash = null)
    {
        await using var context = _factory.CreateDbContext();
        var video = new Video { Url = url, Title = title, FilePath = file, FileHash = hash, Status = DownloadStatus.Complete, CreatedAt = DateTime.UtcNow };
        context.Videos.Add(video);
        await context.SaveChangesAsync();
        return video;
    }

    [Fact]
    public async Task SameVideoId_ShouldBeOneGroup()
    {
        await AddAsync("https://www.youtube.com/watch?v=aaaaaaaaaaa", "In channel A");
        await AddAsync("https://youtu.be/aaaaaaaaaaa", "In channel B");
        await AddAsync("https://www.youtube.com/watch?v=bbbbbbbbbbb", "Other");

        var groups = await _finder.FindAsync(compareFiles: false);

        groups.Should().ContainSingle().Which.Videos.Select(v => v.Title).Should().BeEquivalentTo("In channel A", "In channel B");
        _hashes.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SameFileContents_ShouldBeAGroup_AndOnlyFilesWithoutAHashOfASharedSizeAreHashed()
    {
        await AddAsync("https://example.com/1", "Copy one", MakeFile("one.mp4", "same"));
        await AddAsync("https://example.com/2", "Copy two", MakeFile("two.mp4", "same"));
        await AddAsync("https://example.com/3", "Different size", MakeFile("three.mp4", "a longer file"));
        await AddAsync("https://example.com/4", "Already hashed", MakeFile("four.mp4", "diff"), hash: "stored");

        var groups = await _finder.FindAsync(compareFiles: true);

        groups.Should().ContainSingle(g => g.Reason == "Same file contents")
            .Which.Videos.Select(v => v.Title).Should().BeEquivalentTo("Copy one", "Copy two");
        _hashes.Verify(h => h.CalculateSha256Async(It.Is<string>(p => p.EndsWith("three.mp4")), It.IsAny<CancellationToken>()), Times.Never);
        _hashes.Verify(h => h.CalculateSha256Async(It.Is<string>(p => p.EndsWith("four.mp4")), It.IsAny<CancellationToken>()), Times.Never);
        await using var context = _factory.CreateDbContext();
        (await context.Videos.CountAsync(v => v.FileHash == "hash-of-same")).Should().Be(2, "the hashes are kept for next time");
    }

    [Fact]
    public async Task Remove_WithFiles_ShouldDeleteTheVideoAndItsSideFilesAndNothingElse()
    {
        var video = MakeFile("Talk.mp4", "v");
        var thumbnail = MakeFile("Talk.jpg", "t");
        var info = MakeFile("Talk.info.json", "{}");
        var subtitle = MakeFile("Talk.en.vtt", "s");
        var other = MakeFile("Other talk.mp4", "o");
        var otherThumbnail = MakeFile("Other talk.jpg", "ot");
        var added = await AddAsync("https://example.com/talk", "Talk", video);

        var deleted = await _finder.RemoveAsync(added.Id, deleteFiles: true);

        deleted.Should().BeEquivalentTo(video, thumbnail, info, subtitle);
        System.IO.File.Exists(other).Should().BeTrue();
        System.IO.File.Exists(otherThumbnail).Should().BeTrue();
        await using var context = _factory.CreateDbContext();
        (await context.Videos.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Remove_WithoutFiles_ShouldOnlyRemoveTheRow()
    {
        var video = MakeFile("Keep.mp4", "v");
        var added = await AddAsync("https://example.com/keep", "Keep", video);

        (await _finder.RemoveAsync(added.Id, deleteFiles: false)).Should().BeEmpty();

        System.IO.File.Exists(video).Should().BeTrue();
    }

    [Fact]
    public async Task ViewModel_ShouldAskBeforeDeletingFiles_AndDropAGroupOfOne()
    {
        await AddAsync("https://www.youtube.com/watch?v=ccccccccccc", "First", MakeFile("First.mp4", "1"));
        await AddAsync("https://youtu.be/ccccccccccc", "Second", MakeFile("Second.mp4", "2"));
        var viewModel = new DuplicatesViewModel(_finder);
        await viewModel.FindCommand.ExecuteAsync(null);
        viewModel.Groups.Should().ContainSingle();
        viewModel.StatusText.Should().Contain("Found 1 group");

        viewModel.AlsoDeleteFiles = true;
        var second = viewModel.Groups[0].Videos.Single(v => v.Title == "Second");
        await viewModel.RemoveCommand.ExecuteAsync(second);
        viewModel.IsConfirmingDelete.Should().BeTrue();
        System.IO.File.Exists(Path.Combine(_folder, "Second.mp4")).Should().BeTrue("nothing is deleted before the confirmation");

        await viewModel.ConfirmDeleteCommand.ExecuteAsync(null);

        System.IO.File.Exists(Path.Combine(_folder, "Second.mp4")).Should().BeFalse();
        viewModel.Groups.Should().BeEmpty("one video left is no longer a duplicate");
        viewModel.StatusText.Should().Contain("deleted 1 file");
    }
}
