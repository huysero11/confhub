using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class T6_2_RenameColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "W3",
                table: "ScheduleVersions",
                newName: "WasteWeight");

            migrationBuilder.RenameColumn(
                name: "W2",
                table: "ScheduleVersions",
                newName: "LoadWeight");

            migrationBuilder.RenameColumn(
                name: "W1",
                table: "ScheduleVersions",
                newName: "ConflictWeight");

            migrationBuilder.RenameColumn(
                name: "AllergyFlags",
                table: "Registrations",
                newName: "Allergies");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "WasteWeight",
                table: "ScheduleVersions",
                newName: "W3");

            migrationBuilder.RenameColumn(
                name: "LoadWeight",
                table: "ScheduleVersions",
                newName: "W2");

            migrationBuilder.RenameColumn(
                name: "ConflictWeight",
                table: "ScheduleVersions",
                newName: "W1");

            migrationBuilder.RenameColumn(
                name: "Allergies",
                table: "Registrations",
                newName: "AllergyFlags");
        }
    }
}
