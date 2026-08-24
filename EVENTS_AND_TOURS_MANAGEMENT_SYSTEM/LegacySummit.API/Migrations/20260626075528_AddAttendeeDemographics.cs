using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LegacySummit.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendeeDemographics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AgeGroup",
                table: "Attendees",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Expectations",
                table: "Attendees",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "Attendees",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HearAbout",
                table: "Attendees",
                type: "longtext",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AgeGroup",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "Expectations",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "HearAbout",
                table: "Attendees");
        }
    }
}
