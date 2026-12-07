using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using Moq;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class CookiesFileFinderTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "MakeItOfflineTests", $"cookiefiles-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_home))
            Directory.Delete(_home, recursive: true);
    }

    private CookiesFileFinder Finder() => new(CookiesFileFinder.DefaultFolders(_home), Mock.Of<ILoggerService>());

    private string Write(string folder, string name, params string[] lines)
    {
        var dir = Path.Combine(_home, folder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, name);
        File.WriteAllLines(path, lines);
        return path;
    }

    private static string Cookie(string domain) => $"{domain}\tTRUE\t/\tTRUE\t1999999999\tSID\tvalue";

    [Fact]
    public void Find_ShouldPutTheFileWithTheSitesCookiesFirst()
    {
        var vimeo = Write("Downloads", "a.txt", "# Netscape HTTP Cookie File", Cookie(".vimeo.com"));
        var youtube = Write("Desktop", "b.txt", "# Netscape HTTP Cookie File", Cookie(".youtube.com"));
        File.SetLastWriteTimeUtc(youtube, DateTime.UtcNow.AddDays(-5));

        var found = Finder().Find("youtube.com");

        found.Select(f => f.Path).Should().Equal(youtube, vimeo);
        found[0].HasSite.Should().BeTrue();
        found[0].FolderName.Should().Be("Desktop");
        found[1].HasSite.Should().BeFalse();
    }

    [Fact]
    public void Find_ShouldSkipTextFilesThatAreNotCookies()
    {
        Write("Downloads", "notes.txt", Enumerable.Range(0, 30).Select(i => $"line {i}").ToArray());
        Write("Documents", "empty.txt");
        Write("Downloads", "cookies.json", "# Netscape HTTP Cookie File");

        Finder().Find(null).Should().BeEmpty();
    }

    [Fact]
    public void Find_ShouldReadExportsWithoutAHeaderAndHttpOnlyLines()
    {
        var path = Write("Downloads", "export.txt", "#HttpOnly_.www.youtube.com\tTRUE\t/\tTRUE\t0\tSID\tx");

        var found = Finder().Find("https://www.youtube.com/watch?v=1");

        found.Should().ContainSingle().Which.Should().Be(found[0] with { Path = path, HasSite = true });
    }

    [Fact]
    public void Find_ShouldMatchSubdomainsButNotLookalikes()
    {
        Write("Downloads", "music.txt", "# Netscape HTTP Cookie File", Cookie("music.youtube.com"));
        Write("Downloads", "fake.txt", "# Netscape HTTP Cookie File", Cookie("notyoutube.com"));

        Finder().Find("youtube.com").Where(f => f.HasSite).Select(f => Path.GetFileName(f.Path)).Should().Equal("music.txt");
    }

    [Fact]
    public void Find_WithMissingFolders_ShouldFindNothing() => Finder().Find("youtube.com").Should().BeEmpty();

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=1", "youtube.com")]
    [InlineData("www.vimeo.com", "vimeo.com")]
    [InlineData(".example.org", "example.org")]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    public void NormalizeDomain_ShouldKeepTheHostWithoutWww(string? site, string? expected) =>
        CookiesFileFinder.NormalizeDomain(site).Should().Be(expected);
}
