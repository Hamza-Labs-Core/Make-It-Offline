using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MakeItOffline.Avalonia.Data;
using MakeItOffline.Avalonia.Models.Data;
using MakeItOffline.Avalonia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MakeItOffline.Tests.Data;

public sealed class SchemaRepairTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"schema-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }

    private MakeItOfflineDbContext Open()
    {
        return new MakeItOfflineDbContext(new DbContextOptionsBuilder<MakeItOfflineDbContext>()
            .UseSqlite($"Data Source={_path}")
            .Options);
    }

    [Fact]
    public async Task NewDatabase_ShouldHaveEveryTableAndColumnOfTheModel()
    {
        await new DatabaseService(_path).InitializeAsync();

        await using var context = Open();
        foreach (var entity in context.Model.GetEntityTypes().Where(e => e.GetTableName() != null))
        {
            var columns = string.Join(", ", entity.GetProperties().Select(p => $"\"{p.GetColumnName()}\""));
            var sql = $"SELECT {columns} FROM \"{entity.GetTableName()}\" LIMIT 1";
            var read = () => context.Database.ExecuteSqlRawAsync(sql);
            await read.Should().NotThrowAsync(entity.DisplayName());
        }
    }

    [Fact]
    public async Task NewDatabase_ShouldStoreAndReturnAVideo()
    {
        await new DatabaseService(_path).InitializeAsync();

        await using (var context = Open())
        {
            context.Videos.Add(new Video
            {
                Url = "https://example.com/new",
                Title = "New",
                Status = DownloadStatus.Queued,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        await using var other = Open();
        (await other.Videos.Include(v => v.Tags).SingleAsync()).Title.Should().Be("New");
    }

    [Fact]
    public async Task ExistingDatabase_ShouldKeepItsDataAndAcceptASecondRepair()
    {
        await new DatabaseService(_path).InitializeAsync();
        await using (var context = Open())
        {
            context.Channels.Add(new Channel { Url = "https://example.com/c", Name = "Kept", CreatedAt = DateTime.UtcNow });
            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync("ALTER TABLE Channels DROP COLUMN ThumbnailFilePath");
        }

        await new DatabaseService(_path).InitializeAsync();
        await new DatabaseService(_path).InitializeAsync();

        await using var other = Open();
        var channel = await other.Channels.SingleAsync();
        channel.Name.Should().Be("Kept");
        channel.ThumbnailFilePath.Should().BeNull();
    }
}
