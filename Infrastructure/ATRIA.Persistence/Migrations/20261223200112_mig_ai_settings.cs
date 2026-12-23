using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261223200112_mig_ai_settings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AiApiKeys",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                LastFour = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                EncryptedValue = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                AddedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                RetiredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiApiKeys", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AiModelSettings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Job = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                InputPrice = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                OutputPrice = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: true),
                FallbackModel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiModelSettings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AiUsageRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                Job = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                IsFallback = table.Column<bool>(type: "boolean", nullable: false),
                ApiKeyId = table.Column<Guid>(type: "uuid", nullable: true),
                ApiKeyName = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                AudioSeconds = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                InputTokens = table.Column<long>(type: "bigint", nullable: false),
                OutputTokens = table.Column<long>(type: "bigint", nullable: false),
                InputPrice = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                OutputPrice = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: true),
                CostUsd = table.Column<decimal>(type: "numeric(14,8)", precision: 14, scale: 8, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiUsageRecords", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiUsageRecords_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiUsageRecords_ApiKeyId",
            table: "AiUsageRecords",
            column: "ApiKeyId");

        migrationBuilder.CreateIndex(
            name: "IX_AiUsageRecords_CompanyId_CreatedAt",
            table: "AiUsageRecords",
            columns: new[] { "CompanyId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AiUsageRecords_CreatedAt",
            table: "AiUsageRecords",
            column: "CreatedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiApiKeys");

        migrationBuilder.DropTable(
            name: "AiModelSettings");

        migrationBuilder.DropTable(
            name: "AiUsageRecords");
    }
}
