using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ALARBA_SITIN_SYSTEM.Migrations
{
    /// <inheritdoc />
    public partial class AddLabPC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LabPCs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LabName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PCNumber = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabPCs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LabPCs_LabName_PCNumber",
                table: "LabPCs",
                columns: new[] { "LabName", "PCNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LabPCs");
        }
    }
}
