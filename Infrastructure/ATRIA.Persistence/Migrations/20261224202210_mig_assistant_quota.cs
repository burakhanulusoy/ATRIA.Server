using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224202210_mig_assistant_quota : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CustomDailyQuestionLimit",
            table: "CompanyAiSettings",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AssistantAnswerRatings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                Rating = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantAnswerRatings", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantAnswerRatings_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "AssistantDailyUsages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                QuestionCount = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantDailyUsages", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantDailyUsages_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AssistantDailyUsages_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AssistantAnswerRatings_CompanyId",
            table: "AssistantAnswerRatings",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantAnswerRatings_CreatedAt",
            table: "AssistantAnswerRatings",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantAnswerRatings_MessageId",
            table: "AssistantAnswerRatings",
            column: "MessageId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AssistantDailyUsages_CompanyId",
            table: "AssistantDailyUsages",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantDailyUsages_Day",
            table: "AssistantDailyUsages",
            column: "Day");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantDailyUsages_UserId_Day",
            table: "AssistantDailyUsages",
            columns: new[] { "UserId", "Day" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AssistantAnswerRatings");

        migrationBuilder.DropTable(
            name: "AssistantDailyUsages");

        migrationBuilder.DropColumn(
            name: "CustomDailyQuestionLimit",
            table: "CompanyAiSettings");
    }
}
