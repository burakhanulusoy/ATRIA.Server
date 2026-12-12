using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212200342_mig_leave_decisions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "LeaveRequests",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<string>(
            name: "ActorName",
            table: "LeaveRequestHistories",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ActorRole",
            table: "LeaveRequestHistories",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "xmin",
            table: "LeaveRequests");

        migrationBuilder.DropColumn(
            name: "ActorName",
            table: "LeaveRequestHistories");

        migrationBuilder.DropColumn(
            name: "ActorRole",
            table: "LeaveRequestHistories");
    }
}
