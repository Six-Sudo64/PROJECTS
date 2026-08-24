using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LegacySummit.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUserAttendeeRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AttendeeId",
                table: "TicketRequests",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "UserId",
                table: "TicketRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_TicketRequests_UserId",
                table: "TicketRequests",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TicketRequests_Users_UserId",
                table: "TicketRequests",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TicketRequests_Users_UserId",
                table: "TicketRequests");

            migrationBuilder.DropIndex(
                name: "IX_TicketRequests_UserId",
                table: "TicketRequests");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "TicketRequests");

            migrationBuilder.AlterColumn<int>(
                name: "AttendeeId",
                table: "TicketRequests",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
