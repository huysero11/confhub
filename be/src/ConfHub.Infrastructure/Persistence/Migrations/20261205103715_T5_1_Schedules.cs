using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class T5_1_Schedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScheduleVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    BaseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    W1 = table.Column<double>(type: "float", nullable: false),
                    W2 = table.Column<double>(type: "float", nullable: false),
                    W3 = table.Column<double>(type: "float", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DurationMs = table.Column<int>(type: "int", nullable: true),
                    ConflictCount = table.Column<int>(type: "int", nullable: true),
                    LoadStdDev = table.Column<double>(type: "float", nullable: true),
                    WastedSeats = table.Column<int>(type: "int", nullable: true),
                    Objective = table.Column<double>(type: "float", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleVersions_Conferences_ConferenceId",
                        column: x => x.ConferenceId,
                        principalTable: "Conferences",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ScheduleVersions_ScheduleVersions_BaseVersionId",
                        column: x => x.BaseVersionId,
                        principalTable: "ScheduleVersions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ScheduleItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConferenceDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartTime = table.Column<TimeOnly>(type: "time(0)", nullable: true),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsLocked = table.Column<bool>(type: "bit", nullable: false),
                    UnplacedReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleItems_ConferenceDays_ConferenceDayId",
                        column: x => x.ConferenceDayId,
                        principalTable: "ConferenceDays",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ScheduleItems_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ScheduleItems_ScheduleVersions_VersionId",
                        column: x => x.VersionId,
                        principalTable: "ScheduleVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScheduleItems_Sessions_SessionId",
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
                value: "[\"Conference.Manage\",\"Room.Manage\",\"Session.Manage\",\"Speaker.Manage\",\"Ticket.Manage\",\"Registration.Manage\",\"Schedule.Manage\"]");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleItems_ConferenceDayId",
                table: "ScheduleItems",
                column: "ConferenceDayId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleItems_RoomId",
                table: "ScheduleItems",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleItems_SessionId",
                table: "ScheduleItems",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleItems_VersionId_SessionId",
                table: "ScheduleItems",
                columns: new[] { "VersionId", "SessionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_BaseVersionId",
                table: "ScheduleVersions",
                column: "BaseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_ConferenceId_Number",
                table: "ScheduleVersions",
                columns: new[] { "ConferenceId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_OnePublished",
                table: "ScheduleVersions",
                column: "ConferenceId",
                unique: true,
                filter: "[Status] = N'Published'");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleVersions_OneRunning",
                table: "ScheduleVersions",
                column: "ConferenceId",
                unique: true,
                filter: "[Status] = N'Running'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScheduleItems");

            migrationBuilder.DropTable(
                name: "ScheduleVersions");

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0199e0a0-0000-7000-8000-000000000002"),
                column: "Permissions",
                value: "[\"Conference.Manage\",\"Room.Manage\",\"Session.Manage\",\"Speaker.Manage\",\"Ticket.Manage\",\"Registration.Manage\"]");
        }
    }
}
