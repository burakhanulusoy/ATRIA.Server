using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212142233_mig_leaves : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ExcuseLeaveDaysPerYear",
            table: "Companies",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "CompanyHolidays",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                IsHalfDay = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyHolidays", x => x.Id);
                table.ForeignKey(
                    name: "FK_CompanyHolidays_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "LeaveBalanceAdjustments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                Days = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: false),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                AdjustedById = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveBalanceAdjustments", x => x.Id);
                table.ForeignKey(
                    name: "FK_LeaveBalanceAdjustments_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveBalanceAdjustments_Users_AdjustedById",
                    column: x => x.AdjustedById,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveBalanceAdjustments_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "LeaveRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                HalfDay = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Days = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: false),
                Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                DocumentStorageKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                DocumentFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                DocumentContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_LeaveRequests_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveRequests_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "LeaveRequestHistories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LeaveRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveRequestHistories", x => x.Id);
                table.ForeignKey(
                    name: "FK_LeaveRequestHistories_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveRequestHistories_LeaveRequests_LeaveRequestId",
                    column: x => x.LeaveRequestId,
                    principalTable: "LeaveRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveRequestHistories_Users_ActorId",
                    column: x => x.ActorId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CompanyHolidays_CompanyId_Date",
            table: "CompanyHolidays",
            columns: new[] { "CompanyId", "Date" },
            unique: true,
            filter: "\"IsDeleted\" = false");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalanceAdjustments_AdjustedById",
            table: "LeaveBalanceAdjustments",
            column: "AdjustedById");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalanceAdjustments_CompanyId",
            table: "LeaveBalanceAdjustments",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalanceAdjustments_UserId_Year",
            table: "LeaveBalanceAdjustments",
            columns: new[] { "UserId", "Year" });

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequestHistories_ActorId",
            table: "LeaveRequestHistories",
            column: "ActorId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequestHistories_CompanyId",
            table: "LeaveRequestHistories",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequestHistories_LeaveRequestId",
            table: "LeaveRequestHistories",
            column: "LeaveRequestId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequests_CompanyId_Status",
            table: "LeaveRequests",
            columns: new[] { "CompanyId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequests_UserId_StartDate",
            table: "LeaveRequests",
            columns: new[] { "UserId", "StartDate" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CompanyHolidays");

        migrationBuilder.DropTable(
            name: "LeaveBalanceAdjustments");

        migrationBuilder.DropTable(
            name: "LeaveRequestHistories");

        migrationBuilder.DropTable(
            name: "LeaveRequests");

        migrationBuilder.DropColumn(
            name: "ExcuseLeaveDaysPerYear",
            table: "Companies");
    }
}
