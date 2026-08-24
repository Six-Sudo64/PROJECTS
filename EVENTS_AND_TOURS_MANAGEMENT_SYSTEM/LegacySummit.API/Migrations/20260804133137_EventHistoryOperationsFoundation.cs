using System;
using LegacySummit.API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using MySql.EntityFrameworkCore.Metadata;

namespace LegacySummit.API.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260804133137_EventHistoryOperationsFoundation")]
public class EventHistoryOperationsFoundation : Migration
{
	protected override void Up(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.AddColumn<int>("EventId", "ExternalScans", "int", null, null, rowVersion: false, null, nullable: true);
		migrationBuilder.AddColumn<DateTime>("EvaluationCloseAt", "Events", "datetime(6)", null, null, rowVersion: false, null, nullable: true);
		migrationBuilder.AddColumn<bool>("EvaluationEnabled", "Events", "tinyint(1)", null, null, rowVersion: false, null, nullable: false, true);
		migrationBuilder.AddColumn<DateTime>("EvaluationOpenAt", "Events", "datetime(6)", null, null, rowVersion: false, null, nullable: true);
		migrationBuilder.AddColumn<bool>("IsLegacyArchive", "Events", "tinyint(1)", null, null, rowVersion: false, null, nullable: false, false);
		migrationBuilder.AddColumn<int>("AttendeeId", "Evaluations", "int", null, null, rowVersion: false, null, nullable: true);
		migrationBuilder.AddColumn<int>("EventId", "Evaluations", "int", null, null, rowVersion: false, null, nullable: true);
		migrationBuilder.CreateTable("EventAttendances", delegate(ColumnsBuilder table)
		{
			OperationBuilder<AddColumnOperation> eventAttendanceId = table.Column<int>("int").Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn);
			OperationBuilder<AddColumnOperation> eventId = table.Column<int>("int");
			OperationBuilder<AddColumnOperation> attendeeId = table.Column<int>("int");
			OperationBuilder<AddColumnOperation> eventTicketTypeId = table.Column<int>("int", null, null, rowVersion: false, null, nullable: true);
			OperationBuilder<AddColumnOperation> ticketId = table.Column<int>("int", null, null, rowVersion: false, null, nullable: true);
			int? maxLength = 80;
			OperationBuilder<AddColumnOperation> ticketTypeNameSnapshot = table.Column<string>("varchar(80)", null, maxLength);
			maxLength = 24;
			OperationBuilder<AddColumnOperation> status = table.Column<string>("varchar(24)", null, maxLength);
			maxLength = 32;
			return new
			{
				EventAttendanceId = eventAttendanceId,
				EventId = eventId,
				AttendeeId = attendeeId,
				EventTicketTypeId = eventTicketTypeId,
				TicketId = ticketId,
				TicketTypeNameSnapshot = ticketTypeNameSnapshot,
				Status = status,
				Source = table.Column<string>("varchar(32)", null, maxLength),
				RegisteredAt = table.Column<DateTime>("datetime(6)"),
				ApprovedAt = table.Column<DateTime>("datetime(6)", null, null, rowVersion: false, null, nullable: true),
				CheckedInAt = table.Column<DateTime>("datetime(6)", null, null, rowVersion: false, null, nullable: true)
			};
		}, null, table =>
		{
			table.PrimaryKey("PK_EventAttendances", x => x.EventAttendanceId);
			table.ForeignKey("FK_EventAttendances_Attendees_AttendeeId", x => x.AttendeeId, "Attendees", "AttendeeId", null, ReferentialAction.NoAction, ReferentialAction.Restrict);
			table.ForeignKey("FK_EventAttendances_EventTicketTypes_EventTicketTypeId", x => x.EventTicketTypeId, "EventTicketTypes", "EventTicketTypeId", null, ReferentialAction.NoAction, ReferentialAction.Restrict);
			table.ForeignKey("FK_EventAttendances_Events_EventId", x => x.EventId, "Events", "EventId", null, ReferentialAction.NoAction, ReferentialAction.Restrict);
			table.ForeignKey("FK_EventAttendances_Tickets_TicketId", x => x.TicketId, "Tickets", "TicketId", null, ReferentialAction.NoAction, ReferentialAction.Restrict);
		}).Annotation("MySQL:Charset", "utf8mb4");
		migrationBuilder.CreateTable("SystemSettings", delegate(ColumnsBuilder table)
		{
			OperationBuilder<AddColumnOperation> systemSettingId = table.Column<int>("int").Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn);
			int? maxLength = 120;
			OperationBuilder<AddColumnOperation> key = table.Column<string>("varchar(120)", null, maxLength);
			OperationBuilder<AddColumnOperation> valueJson = table.Column<string>("longtext");
			maxLength = 300;
			return new
			{
				SystemSettingId = systemSettingId,
				Key = key,
				ValueJson = valueJson,
				Description = table.Column<string>("varchar(300)", null, maxLength),
				UpdatedByUserId = table.Column<int>("int", null, null, rowVersion: false, null, nullable: true),
				UpdatedAt = table.Column<DateTime>("datetime(6)", null, null, rowVersion: false, null, nullable: false, null, "CURRENT_TIMESTAMP(6)")
			};
		}, null, table =>
		{
			table.PrimaryKey("PK_SystemSettings", x => x.SystemSettingId);
		}).Annotation("MySQL:Charset", "utf8mb4");
		migrationBuilder.CreateIndex("IX_ExternalScans_EventId", "ExternalScans", "EventId");
		migrationBuilder.CreateIndex("IX_Evaluations_AttendeeId", "Evaluations", "AttendeeId");
		migrationBuilder.CreateIndex("IX_Evaluations_EventId_AttendeeId", "Evaluations", new string[2] { "EventId", "AttendeeId" });
		migrationBuilder.CreateIndex("IX_EventAttendances_AttendeeId", "EventAttendances", "AttendeeId");
		migrationBuilder.CreateIndex("IX_EventAttendances_EventId_AttendeeId", "EventAttendances", new string[2] { "EventId", "AttendeeId" }, null, unique: true);
		migrationBuilder.CreateIndex("IX_EventAttendances_EventTicketTypeId", "EventAttendances", "EventTicketTypeId");
		migrationBuilder.CreateIndex("IX_EventAttendances_TicketId", "EventAttendances", "TicketId", null, unique: true);
		migrationBuilder.CreateIndex("IX_SystemSettings_Key", "SystemSettings", "Key", null, unique: true);
		migrationBuilder.Sql("\n                INSERT INTO `Events`\n                    (`EventName`, `Description`, `Venue`, `VenueAddress`, `VenueLatitude`, `VenueLongitude`,\n                     `StartDate`, `EndDate`, `SalesOpenAt`, `SalesCloseAt`, `Capacity`, `Status`, `Currency`,\n                     `ApprovalMode`, `RequiredApprovals`, `ReservationMinutes`, `MobileCheckInEnabled`,\n                     `MobileCheckInOpenAt`, `MobileCheckInCloseAt`, `CheckInRadiusMeters`, `SelfieRequired`,\n                     `LocationRequired`, `EvaluationEnabled`, `EvaluationOpenAt`, `EvaluationCloseAt`,\n                     `IsLegacyArchive`, `ContactEmail`, `ContactPhone`, `CreatedByUserId`, `CreatedAt`, `UpdatedAt`)\n                SELECT\n                    'Legacy Leadership Summit 2026',\n                    'Scenery Events and Tours annual leadership summit. This archived event was reconstructed from the original registration, ticket category, check-in, external scan and evaluation records.',\n                    'Manthabiseng Convention Center',\n                    'MFGX+J6W, Maseru, Lesotho',\n                    -29.3174000, 27.4834000,\n                    '2026-07-04 08:00:00', '2026-07-04 20:00:00',\n                    '2026-06-01 08:00:00', '2026-07-04 18:00:00',\n                    COUNT(*), 'completed', 'LSL', 'manual', 1, 1440, 0,\n                    NULL, NULL, 250, 1, 1, 1,\n                    '2026-07-04 20:00:00', '2026-07-31 23:59:59', 1,\n                    'it@scenery.co.ls', '+26659462702', NULL,\n                    '2026-06-01 08:00:00', '2026-08-04 13:31:37'\n                FROM `Attendees`\n                WHERE `RegistrationDate` < '2026-07-05 00:00:00'\n                  AND NOT EXISTS (SELECT 1 FROM `Events` WHERE `EventName` = 'Legacy Leadership Summit 2026');\n            ");
		migrationBuilder.Sql("\n                INSERT INTO `EventTicketTypes`\n                    (`EventId`, `Name`, `Description`, `Benefits`, `Price`, `Capacity`, `IsActive`, `SortOrder`)\n                SELECT e.`EventId`, t.`TypeName`,\n                    CONCAT('Historical ', t.`TypeName`, ' ticket category for Legacy Leadership Summit 2026.'),\n                    CASE t.`TypeName`\n                        WHEN 'VVIP' THEN 'Archived VVIP access'\n                        WHEN 'VIP' THEN 'Archived VIP access'\n                        ELSE 'Archived general admission'\n                    END,\n                    t.`Fee`, (SELECT COUNT(*) FROM `Attendees` a WHERE a.`AttendeeTypeId` = t.`TypeId`\n                        AND a.`RegistrationDate` < '2026-07-05 00:00:00'), 1,\n                    CASE t.`TypeName` WHEN 'General' THEN 1 WHEN 'VIP' THEN 2 ELSE 3 END\n                FROM `Events` e\n                JOIN `AttendeeTypes` t ON t.`TypeName` IN ('General', 'VIP', 'VVIP')\n                WHERE e.`EventName` = 'Legacy Leadership Summit 2026'\n                  AND NOT EXISTS (SELECT 1 FROM `EventTicketTypes` x\n                    WHERE x.`EventId` = e.`EventId` AND x.`Name` = t.`TypeName`);\n            ");
		migrationBuilder.Sql("\n                INSERT INTO `EventAttendances`\n                    (`EventId`, `AttendeeId`, `EventTicketTypeId`, `TicketId`, `TicketTypeNameSnapshot`,\n                     `Status`, `Source`, `RegisteredAt`, `ApprovedAt`, `CheckedInAt`)\n                SELECT e.`EventId`, a.`AttendeeId`, ett.`EventTicketTypeId`, NULL, at.`TypeName`,\n                    CASE WHEN a.`Status` = 'checked_in' THEN 'attended' ELSE 'approved' END,\n                    'legacy_import', a.`RegistrationDate`, NULL, a.`CheckInTime`\n                FROM `Attendees` a\n                JOIN `AttendeeTypes` at ON at.`TypeId` = a.`AttendeeTypeId`\n                JOIN `Events` e ON e.`EventName` = 'Legacy Leadership Summit 2026'\n                JOIN `EventTicketTypes` ett ON ett.`EventId` = e.`EventId` AND ett.`Name` = at.`TypeName`\n                WHERE a.`RegistrationDate` < '2026-07-05 00:00:00'\n                  AND NOT EXISTS (SELECT 1 FROM `EventAttendances` x\n                    WHERE x.`EventId` = e.`EventId` AND x.`AttendeeId` = a.`AttendeeId`);\n            ");
		migrationBuilder.Sql("\n                UPDATE `CheckInLogs` c\n                JOIN `Events` e ON e.`EventName` = 'Legacy Leadership Summit 2026'\n                SET c.`EventId` = e.`EventId`\n                WHERE c.`EventId` IS NULL AND c.`CheckInTime` < '2026-07-05 23:59:59';\n            ");
		migrationBuilder.Sql("\n                UPDATE `ExternalScans` s\n                JOIN `Events` e ON e.`EventName` = 'Legacy Leadership Summit 2026'\n                SET s.`EventId` = e.`EventId`\n                WHERE s.`EventId` IS NULL;\n            ");
		migrationBuilder.Sql("\n                UPDATE `Evaluations` v\n                JOIN `Events` e ON e.`EventName` = 'Legacy Leadership Summit 2026'\n                SET v.`EventId` = e.`EventId`\n                WHERE v.`EventId` IS NULL AND v.`SubmittedAt` < '2026-08-01 00:00:00';\n            ");
		migrationBuilder.AddForeignKey("FK_Evaluations_Attendees_AttendeeId", "Evaluations", "AttendeeId", "Attendees", null, null, "AttendeeId", ReferentialAction.NoAction, ReferentialAction.Restrict);
		migrationBuilder.AddForeignKey("FK_Evaluations_Events_EventId", "Evaluations", "EventId", "Events", null, null, "EventId", ReferentialAction.NoAction, ReferentialAction.Restrict);
		migrationBuilder.AddForeignKey("FK_ExternalScans_Events_EventId", "ExternalScans", "EventId", "Events", null, null, "EventId", ReferentialAction.NoAction, ReferentialAction.Restrict);
	}

	protected override void Down(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.DropForeignKey("FK_Evaluations_Attendees_AttendeeId", "Evaluations");
		migrationBuilder.DropForeignKey("FK_Evaluations_Events_EventId", "Evaluations");
		migrationBuilder.DropForeignKey("FK_ExternalScans_Events_EventId", "ExternalScans");
		migrationBuilder.DropTable("EventAttendances");
		migrationBuilder.DropTable("SystemSettings");
		migrationBuilder.Sql("\n                UPDATE `CheckInLogs` c\n                JOIN `Events` e ON e.`EventId` = c.`EventId`\n                SET c.`EventId` = NULL\n                WHERE e.`EventName` = 'Legacy Leadership Summit 2026' AND e.`IsLegacyArchive` = 1;\n                UPDATE `ExternalScans` s\n                JOIN `Events` e ON e.`EventId` = s.`EventId`\n                SET s.`EventId` = NULL\n                WHERE e.`EventName` = 'Legacy Leadership Summit 2026' AND e.`IsLegacyArchive` = 1;\n                UPDATE `Evaluations` v\n                JOIN `Events` e ON e.`EventId` = v.`EventId`\n                SET v.`EventId` = NULL\n                WHERE e.`EventName` = 'Legacy Leadership Summit 2026' AND e.`IsLegacyArchive` = 1;\n                DELETE FROM `Events`\n                WHERE `EventName` = 'Legacy Leadership Summit 2026' AND `IsLegacyArchive` = 1;\n            ");
		migrationBuilder.DropIndex("IX_ExternalScans_EventId", "ExternalScans");
		migrationBuilder.DropIndex("IX_Evaluations_AttendeeId", "Evaluations");
		migrationBuilder.DropIndex("IX_Evaluations_EventId_AttendeeId", "Evaluations");
		migrationBuilder.DropColumn("EventId", "ExternalScans");
		migrationBuilder.DropColumn("EvaluationCloseAt", "Events");
		migrationBuilder.DropColumn("EvaluationEnabled", "Events");
		migrationBuilder.DropColumn("EvaluationOpenAt", "Events");
		migrationBuilder.DropColumn("IsLegacyArchive", "Events");
		migrationBuilder.DropColumn("AttendeeId", "Evaluations");
		migrationBuilder.DropColumn("EventId", "Evaluations");
	}

	protected override void BuildTargetModel(ModelBuilder modelBuilder)
	{
		modelBuilder.HasAnnotation("ProductVersion", "8.0.28").HasAnnotation("Relational:MaxIdentifierLength", 64);
		modelBuilder.Entity("LegacySummit.API.Models.ApprovalRecord", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("ApprovalRecordId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<int>("ActorUserId").HasColumnType("int");
			b.Property<int>("ApprovalLevel").HasColumnType("int");
			b.Property<DateTime>("CreatedAt").HasColumnType("datetime(6)");
			b.Property<string>("Decision").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<string>("Notes").IsRequired().HasColumnType("longtext");
			b.Property<int?>("PaymentId").HasColumnType("int");
			b.Property<int>("TicketRequestId").HasColumnType("int");
			b.HasKey("ApprovalRecordId");
			b.HasIndex("ActorUserId");
			b.HasIndex("PaymentId");
			b.HasIndex("TicketRequestId");
			b.ToTable("ApprovalRecords");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Attendee", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("AttendeeId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("AgeGroup").HasColumnType("longtext");
			b.Property<int>("AttendeeTypeId").HasColumnType("int");
			b.Property<DateTime?>("CheckInTime").HasColumnType("datetime(6)");
			b.Property<string>("Country").HasColumnType("longtext");
			b.Property<string>("Email").HasColumnType("varchar(255)");
			b.Property<string>("Expectations").HasColumnType("longtext");
			b.Property<string>("FirstName").HasColumnType("longtext");
			b.Property<string>("Gender").HasColumnType("longtext");
			b.Property<string>("HearAbout").HasColumnType("longtext");
			b.Property<string>("LastName").HasColumnType("longtext");
			b.Property<string>("Organization").HasColumnType("longtext");
			b.Property<string>("Phone").HasColumnType("longtext");
			b.Property<string>("Position").HasColumnType("longtext");
			b.Property<string>("QrCode").HasColumnType("longtext");
			b.Property<DateTime>("RegistrationDate").HasColumnType("datetime(6)");
			b.Property<string>("RegistrationNumber").HasColumnType("varchar(255)");
			b.Property<string>("Status").HasColumnType("longtext");
			b.Property<int?>("UserId").HasColumnType("int");
			b.HasKey("AttendeeId");
			b.HasIndex("AttendeeTypeId");
			b.HasIndex("Email").IsUnique();
			b.HasIndex("RegistrationNumber").IsUnique();
			b.HasIndex("UserId").IsUnique();
			b.ToTable("Attendees");
		});
		modelBuilder.Entity("LegacySummit.API.Models.AttendeeType", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("TypeId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<decimal>("Fee").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("TypeName").HasColumnType("longtext");
			b.HasKey("TypeId");
			b.ToTable("AttendeeTypes");
		});
		modelBuilder.Entity("LegacySummit.API.Models.AuditLog", delegate(EntityTypeBuilder b)
		{
			b.Property<long>("AuditLogId").ValueGeneratedOnAdd().HasColumnType("bigint");
			b.Property<string>("Action").IsRequired().HasMaxLength(100)
				.HasColumnType("varchar(100)");
			b.Property<string>("ActorName").IsRequired().HasMaxLength(160)
				.HasColumnType("varchar(160)");
			b.Property<string>("ActorRole").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<int?>("ActorUserId").HasColumnType("int");
			b.Property<DateTime>("CreatedAt").HasColumnType("datetime(6)");
			b.Property<string>("EntityId").IsRequired().HasMaxLength(80)
				.HasColumnType("varchar(80)");
			b.Property<string>("EntityType").IsRequired().HasMaxLength(80)
				.HasColumnType("varchar(80)");
			b.Property<string>("IpAddress").IsRequired().HasColumnType("longtext");
			b.Property<string>("MetadataJson").IsRequired().HasColumnType("longtext");
			b.Property<string>("Summary").IsRequired().HasColumnType("longtext");
			b.HasKey("AuditLogId");
			b.ToTable("AuditLogs");
		});
		modelBuilder.Entity("LegacySummit.API.Models.CheckinLog", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("LogId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<int>("AttendeeId").HasColumnType("int");
			b.Property<DateTime>("CheckInTime").HasColumnType("datetime(6)");
			b.Property<int?>("CheckedInByUserId").HasColumnType("int");
			b.Property<string>("DeviceInfo").IsRequired().HasColumnType("longtext");
			b.Property<int?>("EventId").HasColumnType("int");
			b.Property<string>("IpAddress").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(64)
				.HasColumnType("varchar(64)")
				.HasDefaultValue("");
			b.Property<decimal?>("Latitude").HasPrecision(10, 7).HasColumnType("decimal(10,7)");
			b.Property<decimal?>("LocationAccuracyMeters").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<decimal?>("Longitude").HasPrecision(10, 7).HasColumnType("decimal(10,7)");
			b.Property<string>("Method").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(40)
				.HasColumnType("varchar(40)")
				.HasDefaultValue("staff_scan");
			b.Property<string>("SelfieContentType").HasMaxLength(100).HasColumnType("varchar(100)");
			b.Property<byte[]>("SelfieData").HasColumnType("longblob");
			b.Property<string>("SelfieSha256").HasMaxLength(64).HasColumnType("varchar(64)");
			b.Property<int?>("TicketId").HasColumnType("int");
			b.Property<bool?>("WithinGeofence").HasColumnType("tinyint(1)");
			b.HasKey("LogId");
			b.HasIndex("AttendeeId");
			b.HasIndex("EventId");
			b.HasIndex("TicketId");
			b.ToTable("CheckinLogs");
		});
		modelBuilder.Entity("LegacySummit.API.Models.CreditTransaction", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("CreditTransactionId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<decimal>("Amount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<int>("AttendeeId").HasColumnType("int");
			b.Property<int>("AuthorizedByUserId").HasColumnType("int");
			b.Property<DateTime>("CreatedAt").HasColumnType("datetime(6)");
			b.Property<string>("Currency").IsRequired().HasMaxLength(3)
				.HasColumnType("varchar(3)");
			b.Property<string>("EntryType").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<int?>("EventId").HasColumnType("int");
			b.Property<DateTime?>("ExpiresAt").HasColumnType("datetime(6)");
			b.Property<string>("Reason").IsRequired().HasColumnType("longtext");
			b.Property<string>("Reference").IsRequired().HasColumnType("longtext");
			b.HasKey("CreditTransactionId");
			b.HasIndex("AttendeeId");
			b.HasIndex("EventId");
			b.ToTable("CreditTransactions");
		});
		modelBuilder.Entity("LegacySummit.API.Models.DiscountCode", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("DiscountCodeId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("Code").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<DateTime>("CreatedAt").HasColumnType("datetime(6)");
			b.Property<int>("CreatedByUserId").HasColumnType("int");
			b.Property<string>("DiscountType").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<DateTime?>("ExpiresAt").HasColumnType("datetime(6)");
			b.Property<bool>("IsActive").HasColumnType("tinyint(1)");
			b.Property<string>("Reason").IsRequired().HasColumnType("longtext");
			b.Property<DateTime?>("StartsAt").HasColumnType("datetime(6)");
			b.Property<int>("TimesUsed").HasColumnType("int");
			b.Property<int?>("UsageLimit").HasColumnType("int");
			b.Property<decimal>("Value").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.HasKey("DiscountCodeId");
			b.HasIndex("EventId", "Code").IsUnique();
			b.ToTable("DiscountCodes");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Evaluation", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("EvaluationId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("AdditionalComments").HasColumnType("longtext");
			b.Property<string>("AgeGroup").HasColumnType("longtext");
			b.Property<bool>("AllowTestimonial").HasColumnType("tinyint(1)");
			b.Property<string>("AttendAgain").HasColumnType("longtext");
			b.Property<int?>("AttendeeId").HasColumnType("int");
			b.Property<string>("BestPart").HasColumnType("longtext");
			b.Property<string>("ChangeSuggestion").HasColumnType("longtext");
			b.Property<string>("Email").HasColumnType("longtext");
			b.Property<int>("EncouragedInnovation").HasColumnType("int");
			b.Property<int?>("EventId").HasColumnType("int");
			b.Property<int>("EventOrganisation").HasColumnType("int");
			b.Property<int>("ExpandedNetwork").HasColumnType("int");
			b.Property<string>("FutureProgrammesJson").HasColumnType("longtext");
			b.Property<string>("FutureSpeakersJson").HasColumnType("longtext");
			b.Property<int>("GainedBusinessInsights").HasColumnType("int");
			b.Property<int>("InspiredLeadership").HasColumnType("int");
			b.Property<bool>("JoinCommunity").HasColumnType("tinyint(1)");
			b.Property<int>("LearnedApplyStrategies").HasColumnType("int");
			b.Property<bool>("MadeValuableConnections").HasColumnType("tinyint(1)");
			b.Property<int>("MotivatedLegacy").HasColumnType("int");
			b.Property<string>("MotivationalTopic").HasColumnType("longtext");
			b.Property<string>("Name").HasColumnType("longtext");
			b.Property<int>("NetworkingOpportunities").HasColumnType("int");
			b.Property<int>("NetworkingRating").HasColumnType("int");
			b.Property<string>("NetworkingTypesWantedJson").HasColumnType("longtext");
			b.Property<string>("Organisation").HasColumnType("longtext");
			b.Property<int>("OverallExperience").HasColumnType("int");
			b.Property<string>("PhoneNumber").HasColumnType("longtext");
			b.Property<string>("PreferredChannel").HasColumnType("longtext");
			b.Property<int>("ProgrammeContent").HasColumnType("int");
			b.Property<int>("RecommendScore").HasColumnType("int");
			b.Property<int>("RegistrationProcess").HasColumnType("int");
			b.Property<int>("RelevanceOfTopics").HasColumnType("int");
			b.Property<string>("SpeakerEvaluationsJson").HasColumnType("longtext");
			b.Property<string>("SpecificSpeakers").HasColumnType("longtext");
			b.Property<DateTime>("SubmittedAt").HasColumnType("datetime(6)");
			b.Property<int>("TimeManagement").HasColumnType("int");
			b.Property<int>("ValueForMoney").HasColumnType("int");
			b.Property<int>("VenueFacilities").HasColumnType("int");
			b.HasKey("EvaluationId");
			b.HasIndex("AttendeeId");
			b.HasIndex("EventId", "AttendeeId");
			b.ToTable("Evaluations");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Event", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("EventId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("ApprovalMode").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(20)
				.HasColumnType("varchar(20)")
				.HasDefaultValue("manual");
			b.Property<int>("Capacity").HasColumnType("int");
			b.Property<int>("CheckInRadiusMeters").ValueGeneratedOnAdd().HasColumnType("int")
				.HasDefaultValue(250);
			b.Property<string>("ContactEmail").IsRequired().HasMaxLength(180)
				.HasColumnType("varchar(180)");
			b.Property<string>("ContactPhone").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<DateTime>("CreatedAt").ValueGeneratedOnAdd().HasColumnType("datetime(6)")
				.HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
			b.Property<int?>("CreatedByUserId").HasColumnType("int");
			b.Property<string>("Currency").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(3)
				.HasColumnType("varchar(3)")
				.HasDefaultValue("LSL");
			b.Property<string>("Description").IsRequired().HasMaxLength(4000)
				.HasColumnType("varchar(4000)");
			b.Property<DateTime>("EndDate").HasColumnType("datetime(6)");
			b.Property<DateTime?>("EvaluationCloseAt").HasColumnType("datetime(6)");
			b.Property<bool>("EvaluationEnabled").ValueGeneratedOnAdd().HasColumnType("tinyint(1)")
				.HasDefaultValue(true);
			b.Property<DateTime?>("EvaluationOpenAt").HasColumnType("datetime(6)");
			b.Property<string>("EventName").IsRequired().HasMaxLength(180)
				.HasColumnType("varchar(180)");
			b.Property<bool>("IsLegacyArchive").ValueGeneratedOnAdd().HasColumnType("tinyint(1)")
				.HasDefaultValue(false);
			b.Property<bool>("LocationRequired").ValueGeneratedOnAdd().HasColumnType("tinyint(1)")
				.HasDefaultValue(true);
			b.Property<DateTime?>("MobileCheckInCloseAt").HasColumnType("datetime(6)");
			b.Property<bool>("MobileCheckInEnabled").HasColumnType("tinyint(1)");
			b.Property<DateTime?>("MobileCheckInOpenAt").HasColumnType("datetime(6)");
			b.Property<int>("RequiredApprovals").ValueGeneratedOnAdd().HasColumnType("int")
				.HasDefaultValue(1);
			b.Property<int>("ReservationMinutes").ValueGeneratedOnAdd().HasColumnType("int")
				.HasDefaultValue(1440);
			b.Property<DateTime?>("SalesCloseAt").HasColumnType("datetime(6)");
			b.Property<DateTime?>("SalesOpenAt").HasColumnType("datetime(6)");
			b.Property<bool>("SelfieRequired").ValueGeneratedOnAdd().HasColumnType("tinyint(1)")
				.HasDefaultValue(true);
			b.Property<DateTime>("StartDate").HasColumnType("datetime(6)");
			b.Property<string>("Status").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(20)
				.HasColumnType("varchar(20)")
				.HasDefaultValue("draft");
			b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime(6)")
				.HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
			b.Property<string>("Venue").IsRequired().HasMaxLength(180)
				.HasColumnType("varchar(180)");
			b.Property<string>("VenueAddress").IsRequired().HasMaxLength(500)
				.HasColumnType("varchar(500)");
			b.Property<decimal?>("VenueLatitude").HasPrecision(10, 7).HasColumnType("decimal(10,7)");
			b.Property<decimal?>("VenueLongitude").HasPrecision(10, 7).HasColumnType("decimal(10,7)");
			b.HasKey("EventId");
			b.ToTable("Events");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventApprover", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("EventApproverId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<int>("ApprovalLevel").HasColumnType("int");
			b.Property<string>("ApproverRole").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<bool>("IsActive").HasColumnType("tinyint(1)");
			b.Property<bool>("IsPrimary").HasColumnType("tinyint(1)");
			b.Property<int?>("UserId").HasColumnType("int");
			b.HasKey("EventApproverId");
			b.HasIndex("EventId");
			b.HasIndex("UserId");
			b.ToTable("EventApprovers");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventAttendance", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("EventAttendanceId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<DateTime?>("ApprovedAt").HasColumnType("datetime(6)");
			b.Property<int>("AttendeeId").HasColumnType("int");
			b.Property<DateTime?>("CheckedInAt").HasColumnType("datetime(6)");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<int?>("EventTicketTypeId").HasColumnType("int");
			b.Property<DateTime>("RegisteredAt").HasColumnType("datetime(6)");
			b.Property<string>("Source").IsRequired().HasMaxLength(32)
				.HasColumnType("varchar(32)");
			b.Property<string>("Status").IsRequired().HasMaxLength(24)
				.HasColumnType("varchar(24)");
			b.Property<int?>("TicketId").HasColumnType("int");
			b.Property<string>("TicketTypeNameSnapshot").IsRequired().HasMaxLength(80)
				.HasColumnType("varchar(80)");
			b.HasKey("EventAttendanceId");
			b.HasIndex("AttendeeId");
			b.HasIndex("EventTicketTypeId");
			b.HasIndex("TicketId").IsUnique();
			b.HasIndex("EventId", "AttendeeId").IsUnique();
			b.ToTable("EventAttendances");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventPaymentMethod", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("EventPaymentMethodId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("AccountIdentifier").IsRequired().HasColumnType("longtext");
			b.Property<string>("AccountName").IsRequired().HasColumnType("longtext");
			b.Property<string>("BankName").IsRequired().HasColumnType("longtext");
			b.Property<string>("BranchCode").IsRequired().HasColumnType("longtext");
			b.Property<string>("DisplayName").IsRequired().HasMaxLength(100)
				.HasColumnType("varchar(100)");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<string>("Instructions").IsRequired().HasColumnType("longtext");
			b.Property<bool>("IsActive").HasColumnType("tinyint(1)");
			b.Property<bool>("IsAutomated").HasColumnType("tinyint(1)");
			b.Property<bool>("IsConfigured").HasColumnType("tinyint(1)");
			b.Property<string>("MerchantCode").IsRequired().HasColumnType("longtext");
			b.Property<string>("MethodType").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<int>("SortOrder").HasColumnType("int");
			b.HasKey("EventPaymentMethodId");
			b.HasIndex("EventId");
			b.ToTable("EventPaymentMethods");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventTicketType", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("EventTicketTypeId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("Benefits").IsRequired().HasColumnType("longtext");
			b.Property<int>("Capacity").HasColumnType("int");
			b.Property<string>("Description").IsRequired().HasColumnType("longtext");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<bool>("IsActive").HasColumnType("tinyint(1)");
			b.Property<string>("Name").IsRequired().HasMaxLength(80)
				.HasColumnType("varchar(80)");
			b.Property<decimal>("Price").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<int>("SortOrder").HasColumnType("int");
			b.HasKey("EventTicketTypeId");
			b.HasIndex("EventId", "Name").IsUnique();
			b.ToTable("EventTicketTypes");
		});
		modelBuilder.Entity("LegacySummit.API.Models.ExternalScan", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("DeviceInfo").IsRequired().HasColumnType("longtext");
			b.Property<int?>("EventId").HasColumnType("int");
			b.Property<string>("QrCodeValue").IsRequired().HasColumnType("longtext");
			b.Property<DateTime>("ScannedAt").HasColumnType("datetime(6)");
			b.HasKey("Id");
			b.HasIndex("EventId");
			b.ToTable("ExternalScans");
		});
		modelBuilder.Entity("LegacySummit.API.Models.FundingContribution", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("FundingContributionId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<decimal>("AgreedAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("ContributionKind").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<string>("ContributorType").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<DateTime>("CreatedAt").HasColumnType("datetime(6)");
			b.Property<int>("CreatedByUserId").HasColumnType("int");
			b.Property<string>("Currency").IsRequired().HasMaxLength(3)
				.HasColumnType("varchar(3)");
			b.Property<string>("Description").IsRequired().HasColumnType("longtext");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<string>("OrganizationName").IsRequired().HasColumnType("longtext");
			b.Property<decimal>("ReceivedAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<DateTime?>("ReceivedAt").HasColumnType("datetime(6)");
			b.Property<string>("Status").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.HasKey("FundingContributionId");
			b.HasIndex("EventId");
			b.ToTable("FundingContributions");
		});
		modelBuilder.Entity("LegacySummit.API.Models.NotificationLog", delegate(EntityTypeBuilder b)
		{
			b.Property<long>("NotificationLogId").ValueGeneratedOnAdd().HasColumnType("bigint");
			b.Property<string>("Channel").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<DateTime>("CreatedAt").HasColumnType("datetime(6)");
			b.Property<string>("ErrorMessage").IsRequired().HasColumnType("longtext");
			b.Property<string>("ProviderMessageId").IsRequired().HasColumnType("longtext");
			b.Property<string>("Recipient").IsRequired().HasColumnType("longtext");
			b.Property<DateTime?>("SentAt").HasColumnType("datetime(6)");
			b.Property<string>("Status").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<string>("TemplateName").IsRequired().HasColumnType("longtext");
			b.Property<int?>("TicketId").HasColumnType("int");
			b.HasKey("NotificationLogId");
			b.HasIndex("TicketId");
			b.ToTable("NotificationLogs");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Payment", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("PaymentId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<decimal>("Amount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<decimal>("AmountDue").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<DateTime?>("ApprovedAt").HasColumnType("datetime(6)");
			b.Property<int?>("ApprovedByUserId").HasColumnType("int");
			b.Property<int>("AttendeeId").HasColumnType("int");
			b.Property<decimal>("ChargebackAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("Currency").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(3)
				.HasColumnType("varchar(3)")
				.HasDefaultValue("LSL");
			b.Property<int?>("EventPaymentMethodId").HasColumnType("int");
			b.Property<bool>("IsAutomatedVerification").HasColumnType("tinyint(1)");
			b.Property<decimal>("NetSettledAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<DateTime?>("PaidAt").HasColumnType("datetime(6)");
			b.Property<string>("PayerName").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(160)
				.HasColumnType("varchar(160)")
				.HasDefaultValue("");
			b.Property<string>("PayerPhone").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(40)
				.HasColumnType("varchar(40)")
				.HasDefaultValue("");
			b.Property<DateTime>("PaymentDate").HasColumnType("datetime(6)");
			b.Property<string>("PaymentMethod").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<decimal>("ProcessingFee").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("ProviderTransactionId").HasMaxLength(160).HasColumnType("varchar(160)");
			b.Property<decimal>("RefundedAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("ReviewNotes").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(4000)
				.HasColumnType("varchar(4000)")
				.HasDefaultValue("");
			b.Property<string>("Status").IsRequired().ValueGeneratedOnAdd()
				.HasMaxLength(40)
				.HasColumnType("varchar(40)")
				.HasDefaultValue("pending");
			b.Property<int?>("TicketRequestId").HasColumnType("int");
			b.Property<string>("TransactionRef").IsRequired().HasMaxLength(100)
				.HasColumnType("varchar(100)");
			b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime(6)")
				.HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
			b.Property<DateTime?>("VerifiedAt").HasColumnType("datetime(6)");
			b.Property<int?>("VerifiedByUserId").HasColumnType("int");
			b.HasKey("PaymentId");
			b.HasIndex("AttendeeId");
			b.HasIndex("EventPaymentMethodId");
			b.HasIndex("ProviderTransactionId");
			b.HasIndex("TicketRequestId");
			b.HasIndex("TransactionRef").IsUnique();
			b.ToTable("Payments");
		});
		modelBuilder.Entity("LegacySummit.API.Models.PaymentProof", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("PaymentProofId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("ContentType").IsRequired().HasMaxLength(100)
				.HasColumnType("varchar(100)");
			b.Property<byte[]>("FileData").IsRequired().HasColumnType("longblob");
			b.Property<string>("FileName").IsRequired().HasColumnType("longtext");
			b.Property<bool>("IsProviderGenerated").HasColumnType("tinyint(1)");
			b.Property<int>("PaymentId").HasColumnType("int");
			b.Property<string>("Sha256").IsRequired().HasMaxLength(64)
				.HasColumnType("varchar(64)");
			b.Property<DateTime>("UploadedAt").HasColumnType("datetime(6)");
			b.Property<int?>("UploadedByUserId").HasColumnType("int");
			b.HasKey("PaymentProofId");
			b.HasIndex("PaymentId");
			b.ToTable("PaymentProofs");
		});
		modelBuilder.Entity("LegacySummit.API.Models.SystemSetting", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("SystemSettingId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("Description").IsRequired().HasMaxLength(300)
				.HasColumnType("varchar(300)");
			b.Property<string>("Key").IsRequired().HasMaxLength(120)
				.HasColumnType("varchar(120)");
			b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime(6)")
				.HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
			b.Property<int?>("UpdatedByUserId").HasColumnType("int");
			b.Property<string>("ValueJson").IsRequired().HasColumnType("longtext");
			b.HasKey("SystemSettingId");
			b.HasIndex("Key").IsUnique();
			b.ToTable("SystemSettings");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Ticket", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("TicketId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<DateTime?>("CheckedInAt").HasColumnType("datetime(6)");
			b.Property<DateTime>("IssuedAt").HasColumnType("datetime(6)");
			b.Property<int>("PrintCount").HasColumnType("int");
			b.Property<int>("QrVersion").HasColumnType("int");
			b.Property<DateTime?>("SentEmailAt").HasColumnType("datetime(6)");
			b.Property<DateTime?>("SentWhatsAppAt").HasColumnType("datetime(6)");
			b.Property<string>("Status").IsRequired().HasMaxLength(20)
				.HasColumnType("varchar(20)");
			b.Property<string>("TicketNumber").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<int>("TicketRequestId").HasColumnType("int");
			b.Property<string>("VoidReason").IsRequired().HasColumnType("longtext");
			b.Property<DateTime?>("VoidedAt").HasColumnType("datetime(6)");
			b.HasKey("TicketId");
			b.HasIndex("TicketNumber").IsUnique();
			b.HasIndex("TicketRequestId").IsUnique();
			b.ToTable("Tickets");
		});
		modelBuilder.Entity("LegacySummit.API.Models.TicketRequest", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("TicketRequestId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<string>("AllocationReason").IsRequired().HasColumnType("longtext");
			b.Property<string>("AllocationType").IsRequired().HasMaxLength(30)
				.HasColumnType("varchar(30)");
			b.Property<decimal>("AmountDue").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<DateTime?>("ApprovedAt").HasColumnType("datetime(6)");
			b.Property<int?>("ApprovedByUserId").HasColumnType("int");
			b.Property<int>("AttendeeId").HasColumnType("int");
			b.Property<decimal>("CreditAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("Currency").IsRequired().HasMaxLength(3)
				.HasColumnType("varchar(3)");
			b.Property<decimal>("CustomerFeeAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<decimal>("DiscountAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<int?>("DiscountCodeId").HasColumnType("int");
			b.Property<int>("EventId").HasColumnType("int");
			b.Property<int>("EventTicketTypeId").HasColumnType("int");
			b.Property<int?>("FundingContributionId").HasColumnType("int");
			b.Property<decimal>("ListPrice").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<string>("PaymentReference").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<string>("RejectionReason").IsRequired().HasColumnType("longtext");
			b.Property<string>("RequestNumber").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<DateTime>("RequestedAt").HasColumnType("datetime(6)");
			b.Property<DateTime>("ReservationExpiresAt").HasColumnType("datetime(6)");
			b.Property<string>("Status").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<decimal>("TaxAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
			b.Property<DateTime>("UpdatedAt").HasColumnType("datetime(6)");
			b.HasKey("TicketRequestId");
			b.HasIndex("AttendeeId");
			b.HasIndex("DiscountCodeId");
			b.HasIndex("EventId");
			b.HasIndex("EventTicketTypeId");
			b.HasIndex("FundingContributionId");
			b.HasIndex("PaymentReference").IsUnique();
			b.HasIndex("RequestNumber").IsUnique();
			b.ToTable("TicketRequests");
		});
		modelBuilder.Entity("LegacySummit.API.Models.User", delegate(EntityTypeBuilder b)
		{
			b.Property<int>("UserId").ValueGeneratedOnAdd().HasColumnType("int");
			b.Property<DateTime>("CreatedAt").ValueGeneratedOnAdd().HasColumnType("datetime(6)")
				.HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
			b.Property<string>("Email").IsRequired().HasMaxLength(180)
				.HasColumnType("varchar(180)");
			b.Property<string>("FullName").IsRequired().HasMaxLength(160)
				.HasColumnType("varchar(160)");
			b.Property<bool>("IsActive").ValueGeneratedOnAdd().HasColumnType("tinyint(1)")
				.HasDefaultValue(true);
			b.Property<DateTime?>("LastLoginAt").HasColumnType("datetime(6)");
			b.Property<string>("PasswordHash").IsRequired().HasColumnType("longtext");
			b.Property<string>("Phone").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<string>("Role").IsRequired().HasMaxLength(40)
				.HasColumnType("varchar(40)");
			b.Property<string>("Username").IsRequired().HasMaxLength(80)
				.HasColumnType("varchar(80)");
			b.HasKey("UserId");
			b.HasIndex("Email").IsUnique();
			b.HasIndex("Username").IsUnique();
			b.ToTable("Users");
		});
		modelBuilder.Entity("LegacySummit.API.Models.ApprovalRecord", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.User", "ActorUser").WithMany().HasForeignKey("ActorUserId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.Payment", "Payment").WithMany().HasForeignKey("PaymentId")
				.OnDelete(DeleteBehavior.Restrict);
			b.HasOne("LegacySummit.API.Models.TicketRequest", "TicketRequest").WithMany("Approvals").HasForeignKey("TicketRequestId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.Navigation("ActorUser");
			b.Navigation("Payment");
			b.Navigation("TicketRequest");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Attendee", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.AttendeeType", "AttendeeType").WithMany().HasForeignKey("AttendeeTypeId")
				.OnDelete(DeleteBehavior.Cascade)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.User", "User").WithOne().HasForeignKey("LegacySummit.API.Models.Attendee", "UserId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("AttendeeType");
			b.Navigation("User");
		});
		modelBuilder.Entity("LegacySummit.API.Models.CheckinLog", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Attendee", "Attendee").WithMany().HasForeignKey("AttendeeId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany().HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict);
			b.HasOne("LegacySummit.API.Models.Ticket", "Ticket").WithMany().HasForeignKey("TicketId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Attendee");
			b.Navigation("Event");
			b.Navigation("Ticket");
		});
		modelBuilder.Entity("LegacySummit.API.Models.CreditTransaction", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Attendee", "Attendee").WithMany().HasForeignKey("AttendeeId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany().HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Attendee");
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.DiscountCode", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany().HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Evaluation", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Attendee", "Attendee").WithMany("Evaluations").HasForeignKey("AttendeeId")
				.OnDelete(DeleteBehavior.Restrict);
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany("Evaluations").HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Attendee");
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventApprover", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany("Approvers").HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Cascade)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.User", "User").WithMany().HasForeignKey("UserId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Event");
			b.Navigation("User");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventAttendance", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Attendee", "Attendee").WithMany("EventAttendances").HasForeignKey("AttendeeId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany("Attendances").HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.EventTicketType", "EventTicketType").WithMany().HasForeignKey("EventTicketTypeId")
				.OnDelete(DeleteBehavior.Restrict);
			b.HasOne("LegacySummit.API.Models.Ticket", "Ticket").WithMany().HasForeignKey("TicketId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Attendee");
			b.Navigation("Event");
			b.Navigation("EventTicketType");
			b.Navigation("Ticket");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventPaymentMethod", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany("PaymentMethods").HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Cascade)
				.IsRequired();
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.EventTicketType", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany("TicketTypes").HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Cascade)
				.IsRequired();
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.ExternalScan", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany("ExternalScans").HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.FundingContribution", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany().HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.Navigation("Event");
		});
		modelBuilder.Entity("LegacySummit.API.Models.NotificationLog", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Ticket", "Ticket").WithMany().HasForeignKey("TicketId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Ticket");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Payment", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Attendee", "Attendee").WithMany().HasForeignKey("AttendeeId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.EventPaymentMethod", "EventPaymentMethod").WithMany().HasForeignKey("EventPaymentMethodId")
				.OnDelete(DeleteBehavior.Restrict);
			b.HasOne("LegacySummit.API.Models.TicketRequest", "TicketRequest").WithMany("Payments").HasForeignKey("TicketRequestId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Attendee");
			b.Navigation("EventPaymentMethod");
			b.Navigation("TicketRequest");
		});
		modelBuilder.Entity("LegacySummit.API.Models.PaymentProof", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Payment", "Payment").WithMany("Proofs").HasForeignKey("PaymentId")
				.OnDelete(DeleteBehavior.Cascade)
				.IsRequired();
			b.Navigation("Payment");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Ticket", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.TicketRequest", "TicketRequest").WithOne("Ticket").HasForeignKey("LegacySummit.API.Models.Ticket", "TicketRequestId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.Navigation("TicketRequest");
		});
		modelBuilder.Entity("LegacySummit.API.Models.TicketRequest", delegate(EntityTypeBuilder b)
		{
			b.HasOne("LegacySummit.API.Models.Attendee", "Attendee").WithMany().HasForeignKey("AttendeeId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.DiscountCode", "DiscountCode").WithMany().HasForeignKey("DiscountCodeId")
				.OnDelete(DeleteBehavior.Restrict);
			b.HasOne("LegacySummit.API.Models.Event", "Event").WithMany().HasForeignKey("EventId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.EventTicketType", "EventTicketType").WithMany().HasForeignKey("EventTicketTypeId")
				.OnDelete(DeleteBehavior.Restrict)
				.IsRequired();
			b.HasOne("LegacySummit.API.Models.FundingContribution", "FundingContribution").WithMany().HasForeignKey("FundingContributionId")
				.OnDelete(DeleteBehavior.Restrict);
			b.Navigation("Attendee");
			b.Navigation("DiscountCode");
			b.Navigation("Event");
			b.Navigation("EventTicketType");
			b.Navigation("FundingContribution");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Attendee", delegate(EntityTypeBuilder b)
		{
			b.Navigation("Evaluations");
			b.Navigation("EventAttendances");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Event", delegate(EntityTypeBuilder b)
		{
			b.Navigation("Approvers");
			b.Navigation("Attendances");
			b.Navigation("Evaluations");
			b.Navigation("ExternalScans");
			b.Navigation("PaymentMethods");
			b.Navigation("TicketTypes");
		});
		modelBuilder.Entity("LegacySummit.API.Models.Payment", delegate(EntityTypeBuilder b)
		{
			b.Navigation("Proofs");
		});
		modelBuilder.Entity("LegacySummit.API.Models.TicketRequest", delegate(EntityTypeBuilder b)
		{
			b.Navigation("Approvals");
			b.Navigation("Payments");
			b.Navigation("Ticket");
		});
	}
}
