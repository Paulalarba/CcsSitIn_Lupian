using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ALARBA_SITIN_SYSTEM.Migrations
{
    /// <inheritdoc />
    public partial class AddLanguageToReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LanguageUsed",
                table: "Reservations",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LanguageUsed",
                table: "Reservations");
        }
    }
}
