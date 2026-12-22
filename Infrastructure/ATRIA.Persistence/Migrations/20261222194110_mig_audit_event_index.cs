using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222194110_mig_audit_event_index : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_EventCode_OccurredAt",
            table: "AuditLogs",
            columns: new[] { "EventCode", "OccurredAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AuditLogs_EventCode_OccurredAt",
            table: "AuditLogs");
    }
}
