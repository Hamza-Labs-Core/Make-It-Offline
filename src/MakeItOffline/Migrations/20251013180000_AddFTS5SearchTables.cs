using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddFTS5SearchTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create SavedSearches table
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

            // Create indexes for SavedSearches
            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_CreatedAt",
                table: "SavedSearches",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_LastUsedAt",
                table: "SavedSearches",
                column: "LastUsedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_IsFavorite",
                table: "SavedSearches",
                column: "IsFavorite");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_Favorites",
                table: "SavedSearches",
                columns: new[] { "IsFavorite", "UseCount" });

            // Create SearchHistories table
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

            // Create indexes for SearchHistories
            migrationBuilder.CreateIndex(
                name: "IX_SearchHistories_SearchedAt",
                table: "SearchHistories",
                column: "SearchedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistories_Query",
                table: "SearchHistories",
                column: "Query");

            migrationBuilder.CreateIndex(
                name: "IX_SearchHistory_QueryDate",
                table: "SearchHistories",
                columns: new[] { "Query", "SearchedAt" });

            // Create FTS5 virtual table for full-text search
            migrationBuilder.Sql(@"
                CREATE VIRTUAL TABLE IF NOT EXISTS videos_fts USING fts5(
                    video_id UNINDEXED,
                    title,
                    description,
                    uploader,
                    tags,
                    content=Videos,
                    content_rowid=Id,
                    tokenize='porter unicode61'
                )
            ");

            // Populate FTS table with existing data
            migrationBuilder.Sql(@"
                INSERT INTO videos_fts(video_id, title, description, uploader, tags)
                SELECT Id, Title, COALESCE(Description, ''), COALESCE(Uploader, ''), ''
                FROM Videos
            ");

            // Create triggers to keep FTS table in sync with Videos table

            // Trigger for INSERT
            migrationBuilder.Sql(@"
                CREATE TRIGGER IF NOT EXISTS videos_fts_insert AFTER INSERT ON Videos
                BEGIN
                    INSERT INTO videos_fts(video_id, title, description, uploader, tags)
                    VALUES (new.Id, new.Title, COALESCE(new.Description, ''), COALESCE(new.Uploader, ''), '');
                END
            ");

            // Trigger for UPDATE
            migrationBuilder.Sql(@"
                CREATE TRIGGER IF NOT EXISTS videos_fts_update AFTER UPDATE ON Videos
                BEGIN
                    UPDATE videos_fts
                    SET title = new.Title,
                        description = COALESCE(new.Description, ''),
                        uploader = COALESCE(new.Uploader, '')
                    WHERE video_id = new.Id;
                END
            ");

            // Trigger for DELETE
            migrationBuilder.Sql(@"
                CREATE TRIGGER IF NOT EXISTS videos_fts_delete AFTER DELETE ON Videos
                BEGIN
                    DELETE FROM videos_fts WHERE video_id = old.Id;
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop triggers
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS videos_fts_insert");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS videos_fts_update");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS videos_fts_delete");

            // Drop FTS5 virtual table
            migrationBuilder.Sql("DROP TABLE IF EXISTS videos_fts");

            // Drop SearchHistories table
            migrationBuilder.DropTable(name: "SearchHistories");

            // Drop SavedSearches table
            migrationBuilder.DropTable(name: "SavedSearches");
        }
    }
}
