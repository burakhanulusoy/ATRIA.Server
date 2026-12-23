using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261223070351_mig_support_guest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ContactCompanyCode",
            table: "SupportTickets",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ContactEmail",
            table: "SupportTickets",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_SupportTickets_ContactEmail_CreatedAt",
            table: "SupportTickets",
            columns: new[] { "ContactEmail", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_SupportTickets_ContactEmail_CreatedAt",
            table: "SupportTickets");

        migrationBuilder.DropColumn(
            name: "ContactCompanyCode",
            table: "SupportTickets");

        migrationBuilder.DropColumn(
            name: "ContactEmail",
            table: "SupportTickets");
    }
}
