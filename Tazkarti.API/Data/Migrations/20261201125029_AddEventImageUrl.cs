using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tazkarti.API.Data.Migrations;

/// <inheritdoc />
public partial class _20261201125029_AddEventImageUrl : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImageUrl",
            table: "Events",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ImageUrl",
            table: "Events");
    }
}
