using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ALARBA_SITIN_SYSTEM.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationSeatSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SeatNumber",
                table: "Reservations",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SeatNumber",
                table: "Reservations");
        }
    }
}
