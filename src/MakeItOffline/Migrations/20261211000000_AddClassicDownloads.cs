using MakeItOffline.Avalonia.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MakeItOffline.Avalonia.Migrations;

// DownloadProfiles is created by SchemaRepair after migrations, so its nullable fields follow
// the existing profile upgrade path. DownloadQueue exists in the original migration history.
[DbContext(typeof(MakeItOfflineDbContext))]
[Migration("20261211000000_AddClassicDownloads")]
public sealed class AddClassicDownloads : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("SkipLibrary", "DownloadQueue", "INTEGER", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<string>("SaveFolder", "DownloadQueue", "TEXT", nullable: true);
        migrationBuilder.AddColumn<string>("OutputFilePath", "DownloadQueue", "TEXT", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("OutputFilePath", "DownloadQueue");
        migrationBuilder.DropColumn("SaveFolder", "DownloadQueue");
        migrationBuilder.DropColumn("SkipLibrary", "DownloadQueue");
    }
}
