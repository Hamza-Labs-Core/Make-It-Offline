using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchAndProfilesFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DownloadProfileId",
                table: "Videos",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DownloadProfileId",
                table: "Playlists",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DownloadProfileId",
                table: "Channels",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DownloadProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Format = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    VideoQuality = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    AudioQuality = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    AudioOnly = table.Column<bool>(type: "INTEGER", nullable: false),
                    AudioFormat = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    EmbedSubtitles = table.Column<bool>(type: "INTEGER", nullable: false),
                    EmbedThumbnail = table.Column<bool>(type: "INTEGER", nullable: false),
                    EmbedMetadata = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsBuiltIn = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false),
                    OutputTemplate = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CustomArguments = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownloadProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SavedSearches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Query = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    FiltersJson = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    SortOptionsJson = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    UseCount = table.Column<int>(type: "INTEGER", nullable: false),
                    IsFavorite = table.Column<bool>(type: "INTEGER", nullable: false),
                    Icon = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedSearches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SearchHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Query = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    ResultCount = table.Column<int>(type: "INTEGER", nullable: false),
                    SearchedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExecutionTimeMs = table.Column<int>(type: "INTEGER", nullable: true),
                    HasInteraction = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchHistories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_DownloadProfileId",
                table: "Videos",
                column: "DownloadProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Playlists_DownloadProfileId",
                table: "Playlists",
                column: "DownloadProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Channels_DownloadProfileId",
                table: "Channels",
                column: "DownloadProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadProfiles_IsBuiltIn",
                table: "DownloadProfiles",
                column: "IsBuiltIn");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadProfiles_IsDefault",
                table: "DownloadProfiles",
                column: "IsDefault");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadProfiles_Name",
                table: "DownloadProfiles",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_CreatedAt",
                table: "SavedSearches",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_Favorites",
                table: "SavedSearches",
                columns: new[] { "IsFavorite", "UseCount" });

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_IsFavorite",
                table: "SavedSearches",
                column: "IsFavorite");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_LastUsedAt",
                table: "SavedSearches",
                column: "LastUsedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistories_Query",
                table: "SearchHistories",
                column: "Query");

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistories_SearchedAt",
                table: "SearchHistories",
                column: "SearchedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistory_QueryDate",
                table: "SearchHistories",
                columns: new[] { "Query", "SearchedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Channels_DownloadProfiles_DownloadProfileId",
                table: "Channels",
                column: "DownloadProfileId",
                principalTable: "DownloadProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Playlists_DownloadProfiles_DownloadProfileId",
                table: "Playlists",
                column: "DownloadProfileId",
                principalTable: "DownloadProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_DownloadProfiles_DownloadProfileId",
                table: "Videos",
                column: "DownloadProfileId",
                principalTable: "DownloadProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Channels_DownloadProfiles_DownloadProfileId",
                table: "Channels");

            migrationBuilder.DropForeignKey(
                name: "FK_Playlists_DownloadProfiles_DownloadProfileId",
                table: "Playlists");

            migrationBuilder.DropForeignKey(
                name: "FK_Videos_DownloadProfiles_DownloadProfileId",
                table: "Videos");

            migrationBuilder.DropTable(
                name: "DownloadProfiles");

            migrationBuilder.DropTable(
                name: "SavedSearches");

            migrationBuilder.DropTable(
                name: "SearchHistories");

            migrationBuilder.DropIndex(
                name: "IX_Videos_DownloadProfileId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Playlists_DownloadProfileId",
                table: "Playlists");

            migrationBuilder.DropIndex(
                name: "IX_Channels_DownloadProfileId",
                table: "Channels");

            migrationBuilder.DropColumn(
                name: "DownloadProfileId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "DownloadProfileId",
                table: "Playlists");

            migrationBuilder.DropColumn(
                name: "DownloadProfileId",
                table: "Channels");
        }
    }
}
