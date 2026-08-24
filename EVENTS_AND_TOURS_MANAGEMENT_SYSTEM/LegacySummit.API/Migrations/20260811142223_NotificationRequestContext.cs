using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LegacySummit.API.Migrations
{
    /// <inheritdoc />
    public partial class NotificationRequestContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TicketRequestId",
                table: "NotificationLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_TicketRequestId",
                table: "NotificationLogs",
                column: "TicketRequestId");

            migrationBuilder.AddForeignKey(
                name: "FK_NotificationLogs_TicketRequests_TicketRequestId",
                table: "NotificationLogs",
                column: "TicketRequestId",
                principalTable: "TicketRequests",
                principalColumn: "TicketRequestId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NotificationLogs_TicketRequests_TicketRequestId",
                table: "NotificationLogs");

            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_TicketRequestId",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "TicketRequestId",
                table: "NotificationLogs");
        }
    }
}
