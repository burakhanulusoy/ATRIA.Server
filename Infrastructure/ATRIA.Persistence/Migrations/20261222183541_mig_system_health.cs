using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222183541_mig_system_health : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServiceHealthSamples",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Service = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                CheckedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ResponseMs = table.Column<int>(type: "integer", nullable: false),
                Error = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceHealthSamples", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ServiceIncidents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Service = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Error = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                AlertSentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RecoverySentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceIncidents", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceHealthSamples_CheckedAt",
            table: "ServiceHealthSamples",
            column: "CheckedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ServiceIncidents_StartedAt",
            table: "ServiceIncidents",
            column: "StartedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ServiceHealthSamples");

        migrationBuilder.DropTable(
            name: "ServiceIncidents");
    }
}
