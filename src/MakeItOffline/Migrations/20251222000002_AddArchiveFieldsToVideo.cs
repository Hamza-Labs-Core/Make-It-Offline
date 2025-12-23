using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddArchiveFieldsToVideo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Videos",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "Videos",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArchivePath",
                table: "Videos",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Videos_IsArchived",
                table: "Videos",
                column: "IsArchived");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_ArchivedAt",
                table: "Videos",
                column: "ArchivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_IsArchived_ArchivedAt",
                table: "Videos",
                columns: new[] { "IsArchived", "ArchivedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Videos_IsArchived",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_ArchivedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_IsArchived_ArchivedAt",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "ArchivePath",
                table: "Videos");
        }
    }
}
