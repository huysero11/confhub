using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class T4_1_TicketTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TicketTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NameVi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(12,0)", precision: 12, scale: 0, nullable: false),
                    Quota = table.Column<int>(type: "int", nullable: false),
                    HeldCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketTypes_Conferences_ConferenceId",
                        column: x => x.ConferenceId,
                        principalTable: "Conferences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0199e0a0-0000-7000-8000-000000000002"),
                column: "Permissions",
                value: "[\"Conference.Manage\",\"Room.Manage\",\"Session.Manage\",\"Speaker.Manage\",\"Ticket.Manage\"]");

            migrationBuilder.CreateIndex(
                name: "IX_TicketTypes_ConferenceId_NameVi",
                table: "TicketTypes",
                columns: new[] { "ConferenceId", "NameVi" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TicketTypes");

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0199e0a0-0000-7000-8000-000000000002"),
                column: "Permissions",
                value: "[\"Conference.Manage\",\"Room.Manage\",\"Session.Manage\",\"Speaker.Manage\"]");
        }
    }
}
