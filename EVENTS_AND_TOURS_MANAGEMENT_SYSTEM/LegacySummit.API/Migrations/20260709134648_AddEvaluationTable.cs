using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace LegacySummit.API.Migrations
{
    /// <inheritdoc />
    public partial class AddEvaluationTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Evaluations",
                columns: table => new
                {
                    EvaluationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    AgeGroup = table.Column<string>(type: "longtext", nullable: true),
                    OverallExperience = table.Column<int>(type: "int", nullable: false),
                    EventOrganisation = table.Column<int>(type: "int", nullable: false),
                    RegistrationProcess = table.Column<int>(type: "int", nullable: false),
                    VenueFacilities = table.Column<int>(type: "int", nullable: false),
                    ProgrammeContent = table.Column<int>(type: "int", nullable: false),
                    TimeManagement = table.Column<int>(type: "int", nullable: false),
                    NetworkingOpportunities = table.Column<int>(type: "int", nullable: false),
                    RelevanceOfTopics = table.Column<int>(type: "int", nullable: false),
                    ValueForMoney = table.Column<int>(type: "int", nullable: false),
                    SpeakerEvaluationsJson = table.Column<string>(type: "longtext", nullable: true),
                    InspiredLeadership = table.Column<int>(type: "int", nullable: false),
                    GainedBusinessInsights = table.Column<int>(type: "int", nullable: false),
                    LearnedApplyStrategies = table.Column<int>(type: "int", nullable: false),
                    EncouragedInnovation = table.Column<int>(type: "int", nullable: false),
                    ExpandedNetwork = table.Column<int>(type: "int", nullable: false),
                    MotivatedLegacy = table.Column<int>(type: "int", nullable: false),
                    MadeValuableConnections = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    NetworkingRating = table.Column<int>(type: "int", nullable: false),
                    NetworkingTypesWantedJson = table.Column<string>(type: "longtext", nullable: true),
                    FutureSpeakersJson = table.Column<string>(type: "longtext", nullable: true),
                    SpecificSpeakers = table.Column<string>(type: "longtext", nullable: true),
                    MotivationalTopic = table.Column<string>(type: "longtext", nullable: true),
                    AttendAgain = table.Column<string>(type: "longtext", nullable: true),
                    RecommendScore = table.Column<int>(type: "int", nullable: false),
                    FutureProgrammesJson = table.Column<string>(type: "longtext", nullable: true),
                    JoinCommunity = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    PreferredChannel = table.Column<string>(type: "longtext", nullable: true),
                    BestPart = table.Column<string>(type: "longtext", nullable: true),
                    ChangeSuggestion = table.Column<string>(type: "longtext", nullable: true),
                    AdditionalComments = table.Column<string>(type: "longtext", nullable: true),
                    AllowTestimonial = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Name = table.Column<string>(type: "longtext", nullable: true),
                    Organisation = table.Column<string>(type: "longtext", nullable: true),
                    Email = table.Column<string>(type: "longtext", nullable: true),
                    PhoneNumber = table.Column<string>(type: "longtext", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evaluations", x => x.EvaluationId);
                })
                .Annotation("MySQL:Charset", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Evaluations");
        }
    }
}
