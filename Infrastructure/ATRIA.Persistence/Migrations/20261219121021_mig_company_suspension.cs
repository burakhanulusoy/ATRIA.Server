using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219121021_mig_company_suspension : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ExpiryWarningDaysLeft",
            table: "Companies",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "ExpiryWarningEndDate",
            table: "Companies",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "SuspendedAt",
            table: "Companies",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SuspensionNote",
            table: "Companies",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SuspensionReason",
            table: "Companies",
            type: "character varying(30)",
            maxLength: 30,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ExpiryWarningDaysLeft",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "ExpiryWarningEndDate",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "SuspendedAt",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "SuspensionNote",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "SuspensionReason",
            table: "Companies");
    }
}
