using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoryApp.Modules.Identity.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261130230500_AddPenName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "pen_name",
            schema: "identity",
            table: "users",
            type: "character varying(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "pen_name",
            schema: "identity",
            table: "users");
    }
}
