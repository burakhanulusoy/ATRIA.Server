using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217090313_mig_audit_logs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Number = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ActorKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                ActorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ActorRole = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                EventCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                TargetType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                TargetId = table.Column<Guid>(type: "uuid", nullable: true),
                TargetName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                TargetDetail = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IpAddress = table.Column<IPAddress>(type: "inet", nullable: true),
                Device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                Changes = table.Column<string>(type: "jsonb", nullable: true),
                Details = table.Column<string>(type: "jsonb", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditLogs_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_CompanyId_OccurredAt",
            table: "AuditLogs",
            columns: new[] { "CompanyId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_Number",
            table: "AuditLogs",
            column: "Number",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditLogs");
    }
}
