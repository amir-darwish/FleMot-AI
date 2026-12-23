using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleMot.Api.Infrastructure.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddSavedWordsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "saved_words",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    word_entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    saved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_saved_words", x => x.id);
                    table.ForeignKey(
                        name: "fk_saved_words_users",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_saved_words_word_entries",
                        column: x => x.word_entry_id,
                        principalTable: "word_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_saved_words_word_entry_id",
                table: "saved_words",
                column: "word_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_saved_words_user_word_entry",
                table: "saved_words",
                columns: new[] { "user_id", "word_entry_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "saved_words");
        }
    }
}
