using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tazkarti.API.Data.Migrations;

/// <inheritdoc />
public partial class _20261201144819_AddEventCategory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Category",
            table: "Events",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Concerts");

        // events that existed before this migration get a real category instead of the default
        migrationBuilder.Sql("UPDATE \"Events\" SET \"Category\" = 'Sports' WHERE \"Title\" = 'Al Ahly vs Zamalek';");
        migrationBuilder.Sql("UPDATE \"Events\" SET \"Category\" = 'Theatre' WHERE \"Title\" = 'Stand-up Comedy Night';");

        migrationBuilder.CreateIndex(
            name: "IX_Events_Category",
            table: "Events",
            column: "Category");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Events_Category",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "Category",
            table: "Events");
    }
}
