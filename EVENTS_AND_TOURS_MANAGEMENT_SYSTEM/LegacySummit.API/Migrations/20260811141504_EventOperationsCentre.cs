using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace LegacySummit.API.Migrations
{
    /// <inheritdoc />
    public partial class EventOperationsCentre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EventWorkItems",
                columns: table => new
                {
                    EventWorkItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false),
                    Phase = table.Column<string>(type: "varchar(24)", maxLength: 24, nullable: false),
                    Workstream = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    Status = table.Column<string>(type: "varchar(24)", maxLength: 24, nullable: false, defaultValue: "not_started"),
                    Priority = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false, defaultValue: "normal"),
                    OwnerRole = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    OwnerUserId = table.Column<int>(type: "int", nullable: true),
                    DueAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    IsCritical = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    EvidenceReference = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    Notes = table.Column<string>(type: "varchar(4000)", maxLength: 4000, nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventWorkItems", x => x.EventWorkItemId);
                    table.ForeignKey(
                        name: "FK_EventWorkItems_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EventWorkItems_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_EventWorkItems_EventId_Phase_Status",
                table: "EventWorkItems",
                columns: new[] { "EventId", "Phase", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_EventWorkItems_OwnerUserId",
                table: "EventWorkItems",
                column: "OwnerUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventWorkItems");
        }
    }
}
