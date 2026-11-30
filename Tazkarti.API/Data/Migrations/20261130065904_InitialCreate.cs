using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tazkarti.API.Data.Migrations;

/// <inheritdoc />
public partial class _20261130065904_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Events",
            columns: table => new
            {
                EventId = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Location = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                EventDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                TicketPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                TotalRows = table.Column<int>(type: "integer", nullable: false),
                SeatsPerRow = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Events", x => x.EventId);
                table.CheckConstraint("CK_Events_SeatsPerRow", "\"SeatsPerRow\" BETWEEN 1 AND 100");
                table.CheckConstraint("CK_Events_TicketPrice", "\"TicketPrice\" >= 0");
                table.CheckConstraint("CK_Events_TotalRows", "\"TotalRows\" BETWEEN 1 AND 26");
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                UserId = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FullName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: false),
                Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.UserId);
            });

        migrationBuilder.CreateTable(
            name: "Seats",
            columns: table => new
            {
                SeatId = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EventId = table.Column<int>(type: "integer", nullable: false),
                RowLabel = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                SeatNumber = table.Column<int>(type: "integer", nullable: false),
                IsBooked = table.Column<bool>(type: "boolean", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Seats", x => x.SeatId);
                table.CheckConstraint("CK_Seats_SeatNumber", "\"SeatNumber\" > 0");
                table.ForeignKey(
                    name: "FK_Seats_Events_EventId",
                    column: x => x.EventId,
                    principalTable: "Events",
                    principalColumn: "EventId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Bookings",
            columns: table => new
            {
                BookingId = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                EventId = table.Column<int>(type: "integer", nullable: false),
                BookingDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                TotalPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bookings", x => x.BookingId);
                table.CheckConstraint("CK_Bookings_TotalPrice", "\"TotalPrice\" >= 0");
                table.ForeignKey(
                    name: "FK_Bookings_Events_EventId",
                    column: x => x.EventId,
                    principalTable: "Events",
                    principalColumn: "EventId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Bookings_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "BookingSeats",
            columns: table => new
            {
                BookingId = table.Column<int>(type: "integer", nullable: false),
                SeatId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BookingSeats", x => new { x.BookingId, x.SeatId });
                table.ForeignKey(
                    name: "FK_BookingSeats_Bookings_BookingId",
                    column: x => x.BookingId,
                    principalTable: "Bookings",
                    principalColumn: "BookingId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BookingSeats_Seats_SeatId",
                    column: x => x.SeatId,
                    principalTable: "Seats",
                    principalColumn: "SeatId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_EventId",
            table: "Bookings",
            column: "EventId");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_Status",
            table: "Bookings",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_UserId",
            table: "Bookings",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_BookingSeats_SeatId",
            table: "BookingSeats",
            column: "SeatId");

        migrationBuilder.CreateIndex(
            name: "IX_Events_EventDate",
            table: "Events",
            column: "EventDate");

        migrationBuilder.CreateIndex(
            name: "IX_Events_IsActive",
            table: "Events",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_Events_Location",
            table: "Events",
            column: "Location");

        migrationBuilder.CreateIndex(
            name: "IX_Events_Title",
            table: "Events",
            column: "Title");

        migrationBuilder.CreateIndex(
            name: "IX_Seats_EventId_RowLabel_SeatNumber",
            table: "Seats",
            columns: new[] { "EventId", "RowLabel", "SeatNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Seats_IsBooked",
            table: "Seats",
            column: "IsBooked");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BookingSeats");

        migrationBuilder.DropTable(
            name: "Bookings");

        migrationBuilder.DropTable(
            name: "Seats");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.DropTable(
            name: "Events");
    }
}
