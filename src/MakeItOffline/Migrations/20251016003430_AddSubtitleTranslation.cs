using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MakeItOffline.Avalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddSubtitleTranslation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TranslationCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SourceLanguage = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    TargetLanguage = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    SourceTextHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SourceText = table.Column<string>(type: "TEXT", nullable: false),
                    TranslatedText = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterCount = table.Column<int>(type: "INTEGER", nullable: false),
                    Provider = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ProviderVersion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastAccessedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AccessCount = table.Column<int>(type: "INTEGER", nullable: false),
                    Metadata = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TranslationCache", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TranslationHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SubtitleFileId = table.Column<int>(type: "INTEGER", nullable: false),
                    ResultSubtitleFileId = table.Column<int>(type: "INTEGER", nullable: true),
                    SourceLanguage = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    TargetLanguage = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    TotalCharacters = table.Column<int>(type: "INTEGER", nullable: false),
                    CachedCharacters = table.Column<int>(type: "INTEGER", nullable: false),
                    BillableCharacters = table.Column<int>(type: "INTEGER", nullable: false),
                    EstimatedCost = table.Column<decimal>(type: "decimal(10,4)", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                    ResultFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Provider = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    EntriesTranslated = table.Column<int>(type: "INTEGER", nullable: false),
                    UniqueTexts = table.Column<int>(type: "INTEGER", nullable: false),
                    CacheHitRate = table.Column<double>(type: "REAL", nullable: false),
                    Metadata = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TranslationHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TranslationHistory_SubtitleFiles_ResultSubtitleFileId",
                        column: x => x.ResultSubtitleFileId,
                        principalTable: "SubtitleFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_TranslationHistory_SubtitleFiles_SubtitleFileId",
                        column: x => x.SubtitleFileId,
                        principalTable: "SubtitleFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TranslationCache_Access",
                table: "TranslationCache",
                column: "LastAccessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationCache_AccessCount",
                table: "TranslationCache",
                column: "AccessCount");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationCache_CreatedAt",
                table: "TranslationCache",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationCache_Lookup",
                table: "TranslationCache",
                columns: new[] { "SourceTextHash", "SourceLanguage", "TargetLanguage" });

            migrationBuilder.CreateIndex(
                name: "IX_TranslationCache_Unique",
                table: "TranslationCache",
                columns: new[] { "SourceTextHash", "SourceLanguage", "TargetLanguage", "Provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TranslationHistory_ResultSubtitleFileId",
                table: "TranslationHistory",
                column: "ResultSubtitleFileId");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationHistory_StartedAt",
                table: "TranslationHistory",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationHistory_Status",
                table: "TranslationHistory",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationHistory_Status_StartedAt",
                table: "TranslationHistory",
                columns: new[] { "Status", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TranslationHistory_SubtitleFile",
                table: "TranslationHistory",
                column: "SubtitleFileId");

            migrationBuilder.CreateIndex(
                name: "IX_TranslationHistory_SubtitleFileId",
                table: "TranslationHistory",
                column: "SubtitleFileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TranslationCache");

            migrationBuilder.DropTable(
                name: "TranslationHistory");
        }
    }
}
