using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduledDownloadsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScheduledDownloads",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Url = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    ChannelId = table.Column<int>(type: "INTEGER", nullable: true),
                    ScheduleType = table.Column<int>(type: "INTEGER", nullable: false),
                    CronExpression = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    NextRunTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastRunTime = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    DownloadProfileId = table.Column<int>(type: "INTEGER", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduledDownloads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduledDownloads_Channels_ChannelId",
                        column: x => x.ChannelId,
                        principalTable: "Channels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ScheduledDownloads_DownloadProfiles_DownloadProfileId",
                        column: x => x.DownloadProfileId,
                        principalTable: "DownloadProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledDownloads_ChannelId",
                table: "ScheduledDownloads",
                column: "ChannelId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledDownloads_DownloadProfileId",
                table: "ScheduledDownloads",
                column: "DownloadProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledDownloads_IsEnabled",
                table: "ScheduledDownloads",
                column: "IsEnabled");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledDownloads_IsEnabled_NextRunTime",
                table: "ScheduledDownloads",
                columns: new[] { "IsEnabled", "NextRunTime" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledDownloads_Name",
                table: "ScheduledDownloads",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledDownloads_NextRunTime",
                table: "ScheduledDownloads",
                column: "NextRunTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScheduledDownloads");
        }
    }
}
