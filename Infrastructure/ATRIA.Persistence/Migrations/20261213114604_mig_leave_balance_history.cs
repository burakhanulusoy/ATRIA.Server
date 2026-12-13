using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213114604_mig_leave_balance_history : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AdjustedByName",
            table: "LeaveBalanceAdjustments",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "AdjustedByRole",
            table: "LeaveBalanceAdjustments",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "LeaveEntitlementChanges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                OldDays = table.Column<int>(type: "integer", nullable: false),
                NewDays = table.Column<int>(type: "integer", nullable: false),
                EffectiveYear = table.Column<int>(type: "integer", nullable: false),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ChangedById = table.Column<Guid>(type: "uuid", nullable: false),
                ChangedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ChangedByRole = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveEntitlementChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_LeaveEntitlementChanges_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveEntitlementChanges_Users_ChangedById",
                    column: x => x.ChangedById,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LeaveEntitlementChanges_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LeaveEntitlementChanges_ChangedById",
            table: "LeaveEntitlementChanges",
            column: "ChangedById");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveEntitlementChanges_CompanyId",
            table: "LeaveEntitlementChanges",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveEntitlementChanges_UserId_EffectiveYear",
            table: "LeaveEntitlementChanges",
            columns: new[] { "UserId", "EffectiveYear" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LeaveEntitlementChanges");

        migrationBuilder.DropColumn(
            name: "AdjustedByName",
            table: "LeaveBalanceAdjustments");

        migrationBuilder.DropColumn(
            name: "AdjustedByRole",
            table: "LeaveBalanceAdjustments");
    }
}
