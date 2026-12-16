using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoryApp.Modules.Stories.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213104408_MakeStoryTitleOptional : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "title",
            schema: "stories",
            table: "stories",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "title",
            schema: "stories",
            table: "stories",
            type: "text",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);
    }
}
