using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class T6_2_Services : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsServiceOptional",
                table: "BreakSlots",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceItemId",
                table: "BreakSlots",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NameVi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(12,0)", precision: 12, scale: 0, nullable: false),
                    QuantityPerRoom = table.Column<int>(type: "int", nullable: true),
                    AvailableQuantity = table.Column<int>(type: "int", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceItems_Conferences_ConferenceId",
                        column: x => x.ConferenceId,
                        principalTable: "Conferences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceItems_Users_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Vouchers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BreakSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vouchers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vouchers_BreakSlots_BreakSlotId",
                        column: x => x.BreakSlotId,
                        principalTable: "BreakSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Vouchers_Registrations_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "Registrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SessionEquipmentRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionEquipmentRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionEquipmentRequests_ServiceItems_ServiceItemId",
                        column: x => x.ServiceItemId,
                        principalTable: "ServiceItems",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SessionEquipmentRequests_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0199e0a0-0000-7000-8000-000000000002"),
                column: "Permissions",
                value: "[\"Conference.Manage\",\"Room.Manage\",\"Session.Manage\",\"Speaker.Manage\",\"Ticket.Manage\",\"Registration.Manage\",\"Schedule.Manage\",\"Service.Manage\"]");

            migrationBuilder.CreateIndex(
                name: "IX_BreakSlots_ServiceItemId",
                table: "BreakSlots",
                column: "ServiceItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceItems_ConferenceId_NameVi",
                table: "ServiceItems",
                columns: new[] { "ConferenceId", "NameVi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceItems_SupplierId",
                table: "ServiceItems",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionEquipmentRequests_ServiceItemId",
                table: "SessionEquipmentRequests",
                column: "ServiceItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionEquipmentRequests_SessionId_ServiceItemId",
                table: "SessionEquipmentRequests",
                columns: new[] { "SessionId", "ServiceItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_BreakSlotId",
                table: "Vouchers",
                column: "BreakSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_Code",
                table: "Vouchers",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_RegistrationId_BreakSlotId",
                table: "Vouchers",
                columns: new[] { "RegistrationId", "BreakSlotId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_BreakSlots_ServiceItems_ServiceItemId",
                table: "BreakSlots",
                column: "ServiceItemId",
                principalTable: "ServiceItems",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BreakSlots_ServiceItems_ServiceItemId",
                table: "BreakSlots");

            migrationBuilder.DropTable(
                name: "SessionEquipmentRequests");

            migrationBuilder.DropTable(
                name: "Vouchers");

            migrationBuilder.DropTable(
                name: "ServiceItems");

            migrationBuilder.DropIndex(
                name: "IX_BreakSlots_ServiceItemId",
                table: "BreakSlots");

            migrationBuilder.DropColumn(
                name: "IsServiceOptional",
                table: "BreakSlots");

            migrationBuilder.DropColumn(
                name: "ServiceItemId",
                table: "BreakSlots");

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0199e0a0-0000-7000-8000-000000000002"),
                column: "Permissions",
                value: "[\"Conference.Manage\",\"Room.Manage\",\"Session.Manage\",\"Speaker.Manage\",\"Ticket.Manage\",\"Registration.Manage\",\"Schedule.Manage\"]");
        }
    }
}
