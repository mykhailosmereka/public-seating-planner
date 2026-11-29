using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SeatingPlanner.Modules.Attendees.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "attendees");

            migrationBuilder.CreateTable(
                name: "Attendees",
                schema: "attendees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attendees", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_CreatedOn_Id",
                schema: "attendees",
                table: "Attendees",
                columns: new[] { "EventId", "CreatedOn", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_FullName_Id",
                schema: "attendees",
                table: "Attendees",
                columns: new[] { "EventId", "FullName", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Attendees",
                schema: "attendees");
        }
    }
}
