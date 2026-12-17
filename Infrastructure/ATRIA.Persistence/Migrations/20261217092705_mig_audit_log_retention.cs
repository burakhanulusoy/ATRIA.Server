using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217092705_mig_audit_log_retention : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AuditLogRetentionMonths",
            table: "Companies",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql("""
                UPDATE "Companies" SET "AuditLogRetentionMonths" = 24;
                """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AuditLogRetentionMonths",
            table: "Companies");
    }
}
