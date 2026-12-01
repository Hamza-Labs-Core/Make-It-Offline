using System;
using System.IO;
using FluentAssertions;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.Services.Import;
using Xunit;

namespace MakeItOffline.Tests.Services.Import;

/// <summary>
/// The app finds the Tartube library from Tartube's own settings, so channels keep downloading into it.
/// </summary>
public sealed class TartubeLocatorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "TartubeLocator-" + Guid.NewGuid().ToString("N"));

    public TartubeLocatorTests() => Directory.CreateDirectory(_root);

    [Fact]
    public void ShouldReadTheDataFolderFromTartubeSettings()
    {
        var data = Directory.CreateDirectory(Path.Combine(_root, "Y")).FullName;
        var settings = WriteSettings("a.json", $"{{\"data_dir\": {System.Text.Json.JsonSerializer.Serialize(data)}, \"other\": 1}}");

        TartubeLocator.ReadDataDirectory(settings).Should().Be(data);
        TartubeLocator.FindDataDirectory([settings]).Should().Be(data);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"data_dir\": \"\"}")]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    public void SettingsWithoutADataFolder_ShouldGiveNothing(string content)
    {
        TartubeLocator.ReadDataDirectory(WriteSettings("bad.json", content)).Should().BeNull();
    }

    [Fact]
    public void ShouldSkipMissingFilesAndFoldersThatAreNotAvailable()
    {
        var data = Directory.CreateDirectory(Path.Combine(_root, "Available")).FullName;
        var offline = WriteSettings("offline.json", "{\"data_dir\": \"Q:\\\\Disconnected drive\"}");
        var good = WriteSettings("good.json", $"{{\"data_dir\": {System.Text.Json.JsonSerializer.Serialize(data)}}}");
        File.SetLastWriteTimeUtc(good, DateTime.UtcNow.AddDays(-1));

        TartubeLocator.FindDataDirectory([Path.Combine(_root, "missing.json"), offline, good]).Should().Be(data);
    }

    [Fact]
    public void UnderATestDataRoot_ShouldNeverLookAtTheMachinesRealTartube()
    {
        var dataRoot = Environment.GetEnvironmentVariable(AppPaths.DataRootVariable);
        dataRoot.Should().NotBeNullOrWhiteSpace("the test project isolates all app data");

        TartubeLocator.SettingsFileCandidates().Should().OnlyContain(path => path.StartsWith(dataRoot!, StringComparison.OrdinalIgnoreCase));
    }

    private string WriteSettings(string name, string content)
    {
        var path = Path.Combine(_root, name);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose() => Directory.Delete(_root, true);
}
