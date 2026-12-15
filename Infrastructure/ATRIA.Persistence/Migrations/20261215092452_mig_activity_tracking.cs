using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215092452_mig_activity_tracking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "KvkkAcceptedVersion",
            table: "Users",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "KvkkVersionAcceptedAt",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ActivityRetentionDays",
            table: "Companies",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "AwayAfterMinutes",
            table: "Companies",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "DailySummaryRetentionMonths",
            table: "Companies",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "ActivityEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_ActivityEvents_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ActivityEvents_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityEvents_CompanyId_OccurredAt",
            table: "ActivityEvents",
            columns: new[] { "CompanyId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityEvents_UserId_OccurredAt",
            table: "ActivityEvents",
            columns: new[] { "UserId", "OccurredAt" });

        migrationBuilder.Sql("""
                UPDATE "Companies" SET "AwayAfterMinutes" = 15, "ActivityRetentionDays" = 90, "DailySummaryRetentionMonths" = 24;
                UPDATE "Users" SET "KvkkAcceptedVersion" = 1, "KvkkVersionAcceptedAt" = "KvkkAcceptedAt" WHERE "KvkkAcceptedAt" IS NOT NULL;
                """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActivityEvents");

        migrationBuilder.DropColumn(
            name: "KvkkAcceptedVersion",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "KvkkVersionAcceptedAt",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "ActivityRetentionDays",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "AwayAfterMinutes",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "DailySummaryRetentionMonths",
            table: "Companies");
    }
}
