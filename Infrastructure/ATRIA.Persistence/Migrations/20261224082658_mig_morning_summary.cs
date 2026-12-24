using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224082658_mig_morning_summary : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "MorningSummarySentOn",
            table: "Companies",
            type: "date",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MorningSummarySentOn",
            table: "Companies");
    }
}
