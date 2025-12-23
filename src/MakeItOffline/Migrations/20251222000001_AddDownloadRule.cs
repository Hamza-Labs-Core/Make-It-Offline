using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddDownloadRule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DownloadRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    Priority = table.Column<int>(type: "INTEGER", nullable: false),
                    LogicOperator = table.Column<int>(type: "INTEGER", nullable: false),
                    ConditionsJson = table.Column<string>(type: "TEXT", nullable: false),
                    ActionsJson = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastMatchedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MatchCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownloadRules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DownloadRules_Name",
                table: "DownloadRules",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadRules_IsEnabled",
                table: "DownloadRules",
                column: "IsEnabled");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadRules_Priority",
                table: "DownloadRules",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadRules_IsEnabled_Priority",
                table: "DownloadRules",
                columns: new[] { "IsEnabled", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_DownloadRules_CreatedAt",
                table: "DownloadRules",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadRules_LastMatchedAt",
                table: "DownloadRules",
                column: "LastMatchedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DownloadRules");
        }
    }
}
