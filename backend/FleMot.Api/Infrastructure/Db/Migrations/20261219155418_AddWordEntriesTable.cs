using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleMot.Api.Infrastructure.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddWordEntriesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "word_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    word = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    learning_language = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    translation_language = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    prompt_version = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    examples = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_word_entries", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_word_entries_word_languages",
                table: "word_entries",
                columns: new[] { "word", "learning_language", "translation_language" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "word_entries");
        }
    }
}
