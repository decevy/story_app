using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoryApp.Modules.Stories.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261210213133_AddPassages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "passages",
            schema: "stories",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                story_id = table.Column<Guid>(type: "uuid", nullable: false),
                number = table.Column<int>(type: "integer", nullable: false),
                writer_id = table.Column<Guid>(type: "uuid", nullable: false),
                seam_before = table.Column<string>(type: "text", nullable: false),
                segments = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_passages", x => x.id);
                table.ForeignKey(
                    name: "fk_passages_stories_story_id",
                    column: x => x.story_id,
                    principalSchema: "stories",
                    principalTable: "stories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_passages_writers_writer_id",
                    column: x => x.writer_id,
                    principalSchema: "stories",
                    principalTable: "writers",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "ix_passages_story_id_number",
            schema: "stories",
            table: "passages",
            columns: new[] { "story_id", "number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_passages_writer_id",
            schema: "stories",
            table: "passages",
            column: "writer_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "passages",
            schema: "stories");
    }
}
