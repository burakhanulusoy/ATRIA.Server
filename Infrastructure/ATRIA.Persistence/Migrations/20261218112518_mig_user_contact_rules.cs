using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261218112518_mig_user_contact_rules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "EmailChangedAt",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PhoneChangedAt",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_CompanyId_PhoneNumber",
            table: "Users",
            columns: new[] { "CompanyId", "PhoneNumber" },
            unique: true,
            filter: "\"PhoneNumber\" IS NOT NULL AND \"Status\" <> 'Closed'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_CompanyId_PhoneNumber",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "EmailChangedAt",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "PhoneChangedAt",
            table: "Users");
    }
}
