using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225080338_mig_message_retention : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Messages_CompanyId",
            table: "Messages");

        migrationBuilder.CreateTable(
            name: "MessageRetentionPolicies",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                Years = table.Column<int>(type: "integer", nullable: false),
                PendingYears = table.Column<int>(type: "integer", nullable: true),
                PendingFrom = table.Column<DateOnly>(type: "date", nullable: true),
                PausedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ResumesOn = table.Column<DateOnly>(type: "date", nullable: true),
                ChangedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MessageRetentionPolicies", x => x.Id);
                table.ForeignKey(
                    name: "FK_MessageRetentionPolicies_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Messages_CompanyId_CreatedAt",
            table: "Messages",
            columns: new[] { "CompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_MessageRetentionPolicies_CompanyId",
            table: "MessageRetentionPolicies",
            column: "CompanyId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MessageRetentionPolicies");

        migrationBuilder.DropIndex(
            name: "IX_Messages_CompanyId_CreatedAt",
            table: "Messages");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_CompanyId",
            table: "Messages",
            column: "CompanyId");
    }
}
