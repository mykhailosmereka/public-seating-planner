using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SeatingPlanner.Modules.Events.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveAttendees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Attendees",
                schema: "events");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Attendees",
                schema: "events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attendees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Attendees_Events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_CreatedOn_Id",
                schema: "events",
                table: "Attendees",
                columns: new[] { "EventId", "CreatedOn", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_FullName_Id",
                schema: "events",
                table: "Attendees",
                columns: new[] { "EventId", "FullName", "Id" });
        }
    }
}
