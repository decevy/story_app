using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoryApp.Modules.Stories.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261209212835_InitialStories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "stories");

        migrationBuilder.CreateTable(
            name: "stories",
            schema: "stories",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "text", nullable: false),
                passage_count = table.Column<int>(type: "integer", nullable: false),
                seam_after_last_passage = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stories", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "writers",
            schema: "stories",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: true),
                position = table.Column<int>(type: "integer", nullable: false),
                story_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_writers", x => x.id);
                table.ForeignKey(
                    name: "fk_writers_stories_story_id",
                    column: x => x.story_id,
                    principalSchema: "stories",
                    principalTable: "stories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_writers_story_id_position",
            schema: "stories",
            table: "writers",
            columns: new[] { "story_id", "position" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "writers",
            schema: "stories");

        migrationBuilder.DropTable(
            name: "stories",
            schema: "stories");
    }
}
