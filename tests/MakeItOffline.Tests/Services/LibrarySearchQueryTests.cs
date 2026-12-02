using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Services.Search;
using Microsoft.Data.Sqlite;
using Xunit;

namespace MakeItOffline.Tests.Services;

/// <summary>
/// What the Library search box understands, and that nothing typed into it can break the full-text query.
/// </summary>
public sealed class LibrarySearchQueryTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        foreach (var sql in new[]
                 {
                     "CREATE TABLE Videos (Id INTEGER PRIMARY KEY, Title TEXT, Description TEXT, Uploader TEXT)",
                     LibraryIndexSetup.SearchTableSql
                 })
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }
    }

    public async Task DisposeAsync() => await _connection.DisposeAsync();

    private async Task MatchAsync(string expression)
    {
        await using var command = _connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM videos_fts WHERE videos_fts MATCH $q";
        command.Parameters.AddWithValue("$q", expression);
        await command.ExecuteScalarAsync();
    }

    [Theory]
    [InlineData("\"")]
    [InlineData("\"\"")]
    [InlineData("\"unclosed phrase")]
    [InlineData("*")]
    [InlineData("**prefix*")]
    [InlineData(":")]
    [InlineData("title:")]
    [InlineData("title:\"\"")]
    [InlineData("(")]
    [InlineData("a) OR (b")]
    [InlineData("NEAR(a b)")]
    [InlineData("NEAR")]
    [InlineData("-")]
    [InlineData("- -- ---")]
    [InlineData("-\"\"")]
    [InlineData("AND")]
    [InlineData("OR")]
    [InlineData("NOT")]
    [InlineData("a OR")]
    [InlineData("OR b")]
    [InlineData("a NOT")]
    [InlineData("^start")]
    [InlineData("{Title}: x")]
    [InlineData("c++ & c#")]
    [InlineData("100% legit_name")]
    [InlineData("it's \"quoted \"\"inside\"\" text\"")]
    [InlineData("tag:")]
    [InlineData("uploader:-")]
    [InlineData("emoji 🎵🎶 only")]
    [InlineData("🎵")]
    [InlineData("'; DROP TABLE Videos; --")]
    [InlineData("\0 null")]
    public async Task AnyInput_ShouldGiveAValidQuery(string input)
    {
        var query = LibrarySearchQuery.Parse(input);

        if (query.MatchExpression is { } match)
            await MatchAsync(match);
        if (query.ExcludeExpression is { } exclude)
            await MatchAsync(exclude);
    }

    [Fact]
    public void Words_ShouldMatchAsPrefixesAndAllBeNeeded()
    {
        var query = LibrarySearchQuery.Parse("seed vid");

        query.MatchExpression.Should().Be("\"seed\"* AND \"vid\"*");
        query.ExcludeExpression.Should().BeNull();
    }

    [Fact]
    public void Phrase_ShouldMatchExactly()
    {
        LibrarySearchQuery.Parse("\"seeded video\" 07").MatchExpression.Should().Be("\"seeded video\" AND \"07\"*");
    }

    [Fact]
    public void Exclusions_ShouldBeKeptApart()
    {
        var query = LibrarySearchQuery.Parse("music -live NOT \"cover song\"");

        query.MatchExpression.Should().Be("\"music\"*");
        query.ExcludeExpression.Should().Be("\"live\"* OR \"cover song\"");
    }

    [Fact]
    public void OnlyExclusions_ShouldHaveNoMatch()
    {
        var query = LibrarySearchQuery.Parse("-live");

        query.MatchExpression.Should().BeNull();
        query.ExcludeExpression.Should().Be("\"live\"*");
        query.IsEmpty.Should().BeFalse();
    }

    [Fact]
    public void Fields_ShouldLimitTheColumn()
    {
        LibrarySearchQuery.Parse("title:cats uploader:\"Big Channel\" desc:dogs channel:x").MatchExpression.Should()
            .Be("Title : \"cats\"* AND Uploader : \"Big Channel\" AND Description : \"dogs\"* AND Uploader : \"x\"*");
    }

    [Fact]
    public void UnknownField_ShouldBeSearchedAsText()
    {
        LibrarySearchQuery.Parse("foo:bar").MatchExpression.Should().Be("\"foo:bar\"*");
    }

    [Fact]
    public void Or_ShouldJoinTheWordsBesideIt()
    {
        LibrarySearchQuery.Parse("cats OR dogs live").MatchExpression.Should().Be("(\"cats\"* OR \"dogs\"*) AND \"live\"*");
    }

    [Fact]
    public void Tags_ShouldNotBeInTheTextQuery()
    {
        var query = LibrarySearchQuery.Parse("tag:lecture -tag:old physics");

        query.MatchExpression.Should().Be("\"physics\"*");
        query.Tags.Should().Equal("lecture");
        query.ExcludedTags.Should().Equal("old");
    }

    [Fact]
    public void Quotes_ShouldBeDoubledInsideAToken()
    {
        LibrarySearchQuery.Parse("say\"hi").MatchExpression.Should().Be("\"say\"\"hi\"*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("- * ( )")]
    public void NothingToSearchFor_ShouldBeEmpty(string? input)
    {
        LibrarySearchQuery.Parse(input).IsEmpty.Should().BeTrue();
    }

    [Theory]
    [InlineData("東京", true)]
    [InlineData("ひらがな", true)]
    [InlineData("カタカナ test", true)]
    [InlineData("Привет мир", false)]
    [InlineData("مرحبا", false)]
    [InlineData("plain", false)]
    public void ChineseAndJapanese_ShouldNeedTheLikeSearch(string input, bool expected)
    {
        LibrarySearchQuery.Parse(input).NeedsLikeSearch.Should().Be(expected);
    }

    [Fact]
    public void TextTerms_ShouldBeAvailableForTheLikeSearch()
    {
        var query = LibrarySearchQuery.Parse("Seeded title:Video -x");

        query.Groups.SelectMany(g => g).Select(t => (t.Text, t.Field)).Should()
            .Equal(("Seeded", SearchField.Any), ("Video", SearchField.Title));
        query.Excluded.Select(t => t.Text).Should().Equal("x");
    }
}
