using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215102302_mig_activity_daily_summary : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "ActivitySummarizedThrough",
            table: "Companies",
            type: "date",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ActivityDailySummaries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                PlannedWorkSeconds = table.Column<int>(type: "integer", nullable: false),
                OnlineSeconds = table.Column<int>(type: "integer", nullable: false),
                ActiveSeconds = table.Column<int>(type: "integer", nullable: false),
                AwaySeconds = table.Column<int>(type: "integer", nullable: false),
                MeetingSeconds = table.Column<int>(type: "integer", nullable: false),
                CallSeconds = table.Column<int>(type: "integer", nullable: false),
                FirstOnlineAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastOnlineAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityDailySummaries", x => x.Id);
                table.ForeignKey(
                    name: "FK_ActivityDailySummaries_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ActivityDailySummaries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityDailySummaries_CompanyId_Date",
            table: "ActivityDailySummaries",
            columns: new[] { "CompanyId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityDailySummaries_UserId_Date",
            table: "ActivityDailySummaries",
            columns: new[] { "UserId", "Date" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActivityDailySummaries");

        migrationBuilder.DropColumn(
            name: "ActivitySummarizedThrough",
            table: "Companies");
    }
}
