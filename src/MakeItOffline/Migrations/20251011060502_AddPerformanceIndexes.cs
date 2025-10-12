using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Videos_ChannelId_CreatedAt",
                table: "Videos",
                columns: new[] { "ChannelId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_Status_CreatedAt",
                table: "Videos",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_Status_DownloadedAt",
                table: "Videos",
                columns: new[] { "Status", "DownloadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_Status_Title",
                table: "Videos",
                columns: new[] { "Status", "Title" });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_Uploader_CreatedAt",
                table: "Videos",
                columns: new[] { "Uploader", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Videos_ChannelId_CreatedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_Status_CreatedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_Status_DownloadedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_Status_Title",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_Uploader_CreatedAt",
                table: "Videos");
        }
    }
}
