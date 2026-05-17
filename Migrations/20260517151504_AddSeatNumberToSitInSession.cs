using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ALARBA_SITIN_SYSTEM.Migrations
{
    /// <inheritdoc />
    public partial class AddSeatNumberToSitInSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SeatNumber",
                table: "SitInSessions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SeatNumber",
                table: "SitInSessions");
        }
    }
}
