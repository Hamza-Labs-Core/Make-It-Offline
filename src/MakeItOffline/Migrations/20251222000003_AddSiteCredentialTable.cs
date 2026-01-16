using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <summary>
    /// Migration to add SiteCredential table for authentication handling
    /// Stores encrypted credentials for private/age-restricted video downloads
    /// </summary>
    public partial class AddSiteCredentialTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteCredentials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SiteDomain = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    EncryptedPassword = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    UseCookies = table.Column<bool>(type: "INTEGER", nullable: false),
                    CookiesFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteCredentials", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SiteCredentials_SiteDomain",
                table: "SiteCredentials",
                column: "SiteDomain");

            migrationBuilder.CreateIndex(
                name: "IX_SiteCredentials_IsEnabled",
                table: "SiteCredentials",
                column: "IsEnabled");

            migrationBuilder.CreateIndex(
                name: "IX_SiteCredentials_SiteDomain_IsEnabled",
                table: "SiteCredentials",
                columns: new[] { "SiteDomain", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_SiteCredentials_CreatedAt",
                table: "SiteCredentials",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteCredentials");
        }
    }
}
