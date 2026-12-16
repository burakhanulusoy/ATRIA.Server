using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216162124_mig_company_lunch_break : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<TimeOnly>(
            name: "LunchEndTime",
            table: "Companies",
            type: "time without time zone",
            nullable: true);

        migrationBuilder.AddColumn<TimeOnly>(
            name: "LunchStartTime",
            table: "Companies",
            type: "time without time zone",
            nullable: true);

        migrationBuilder.Sql("""
                UPDATE "Companies" SET "LunchStartTime" = '12:00', "LunchEndTime" = '13:00';
                """);

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LunchEndTime",
            table: "Companies");

        migrationBuilder.DropColumn(
            name: "LunchStartTime",
            table: "Companies");
    }
}
