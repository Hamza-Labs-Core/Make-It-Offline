using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MakeItOffline.Tests.Services;

public sealed class DatabaseProfileServiceTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("mio-profiles-").FullName;
    private string DefaultPath => Path.Combine(_root, "makeitoffline.db");
    private DatabaseProfileService Open(Func<bool>? busy = null) =>
        new(Path.Combine(_root, "profiles.json"), DefaultPath, new TestLoggerService(), busy);

    [Fact]
    public async Task RegistersLegacyLibraryWithoutChangingIt()
    {
        using (var database = new DatabaseService(DefaultPath)) await database.InitializeAsync();
        SqliteConnection.ClearAllPools();
        var before = File.ReadAllBytes(DefaultPath);
        var service = Open();
        var profile = Assert.Single(service.GetProfiles());
        Assert.Equal("Default Library", profile.Name);
        Assert.Equal(DefaultPath, profile.DatabasePath);
        Assert.Equal(profile, service.GetActiveProfile());
        Assert.Equal(before, File.ReadAllBytes(DefaultPath));
    }

    [Fact]
    public async Task SameFactoryFollowsSwitchAndRestartWithoutMixingVideos()
    {
        using (var database = new DatabaseService(DefaultPath)) await database.InitializeAsync();
        SqliteConnection.ClearAllPools();
        var service = Open();
        IDbContextFactory<MakeItOfflineDbContext> factory = service;
        var first = service.GetActiveProfile();
        var second = await service.CreateProfileAsync("Second", Path.Combine(_root, "second;2.db"));
        var switches = 0;
        service.DatabaseSwitched += (_, _) => switches++;
        await service.SwitchProfileAsync(second.Id);
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Videos.Add(new Video { Title = "Second only", Url = "https://example.com/video" });
            await db.SaveChangesAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.True(await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM sqlite_master WHERE sql LIKE '%USING fts5%'").SingleAsync() > 0);
        }
        Assert.Equal(second.Id, Open().GetActiveProfile().Id);
        await service.SwitchProfileAsync(first.Id);
        using (var db = factory.CreateDbContext()) Assert.Empty(db.Videos);
        await service.SwitchProfileAsync(second.Id);
        using (var db = factory.CreateDbContext()) Assert.Equal("Second only", Assert.Single(db.Videos).Title);
        Assert.Equal(3, switches);
    }

    [Fact]
    public async Task RefusesBusySwitchAndActiveRemoval()
    {
        var service = Open(() => true);
        var active = service.GetActiveProfile();
        var other = await service.CreateProfileAsync("Other");
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SwitchProfileAsync(other.Id));
        Assert.Throws<InvalidOperationException>(() => service.RemoveProfile(active.Id, true));
        Assert.Equal(active, Open().GetActiveProfile());
    }

    [Fact]
    public async Task RenameRemoveAndReattachPreserveFile()
    {
        var service = Open();
        var other = await service.CreateProfileAsync("Other");
        service.RenameProfile(other.Id, "Renamed");
        Assert.Contains(Open().GetProfiles(), p => p.Name == "Renamed");
        service.RemoveProfile(other.Id);
        Assert.True(File.Exists(other.DatabasePath));
        var added = await service.AddExistingDatabaseAsync("Returned", other.DatabasePath);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddExistingDatabaseAsync("Duplicate", other.DatabasePath));
        service.RemoveProfile(added.Id, true);
        Assert.False(File.Exists(other.DatabasePath));
    }

    [Fact]
    public async Task RejectsInvalidOrMissingFileWithoutOverwriting()
    {
        var service = Open();
        var path = Path.Combine(_root, "other.db");
        await Assert.ThrowsAsync<FileNotFoundException>(() => service.AddExistingDatabaseAsync("Missing", path));
        File.WriteAllText(path, "unrelated");
        await Assert.ThrowsAsync<InvalidDataException>(() => service.AddExistingDatabaseAsync("Bad", path));
        await Assert.ThrowsAsync<IOException>(() => service.CreateProfileAsync("Bad", path));
        Assert.Equal("unrelated", File.ReadAllText(path));
        Assert.Single(service.GetProfiles());
    }

    [Fact]
    public async Task MissingSwitchTargetIsNotRecreatedAndDoesNotPublish()
    {
        var service = Open();
        var original = service.GetActiveProfile();
        var next = await service.CreateProfileAsync("External");
        SqliteConnection.ClearAllPools();
        File.Delete(next.DatabasePath);
        var notified = false;
        service.DatabaseSwitched += (_, _) => notified = true;

        await Assert.ThrowsAsync<FileNotFoundException>(() => service.SwitchProfileAsync(next.Id));

        Assert.False(File.Exists(next.DatabasePath));
        Assert.False(notified);
        Assert.Equal(original, Open().GetActiveProfile());
    }

    [Fact]
    public async Task RejectsUnrelatedSqliteDatabaseWithoutChangingIt()
    {
        var service = Open();
        var path = Path.Combine(_root, "unrelated.db");
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE SomethingElse (Id INTEGER PRIMARY KEY)";
            command.ExecuteNonQuery();
        }
        var before = File.ReadAllBytes(path);
        await Assert.ThrowsAsync<InvalidDataException>(() => service.AddExistingDatabaseAsync("Other", path));
        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Single(service.GetProfiles());
    }

    [Fact]
    public async Task RechecksActivityAfterPreparingTarget()
    {
        var checks = 0;
        var service = Open(() => ++checks > 1);
        var active = service.GetActiveProfile();
        var other = await service.CreateProfileAsync("Other");
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SwitchProfileAsync(other.Id));
        Assert.Equal(active, service.GetActiveProfile());
        Assert.Equal(active, Open().GetActiveProfile());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, true);
    }
}
