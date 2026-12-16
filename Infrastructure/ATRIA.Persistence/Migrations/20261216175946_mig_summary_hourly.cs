using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216175946_mig_summary_hourly : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int[]>(
            name: "HourlyOnlineMinutes",
            table: "ActivityDailySummaries",
            type: "integer[]",
            nullable: false,
            defaultValue: new int[0]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "HourlyOnlineMinutes",
            table: "ActivityDailySummaries");
    }
}
