using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214191911_mig_calls : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CallId",
            table: "Messages",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Calls",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                CallerId = table.Column<Guid>(type: "uuid", nullable: false),
                CalleeId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                AnsweredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Calls", x => x.Id);
                table.ForeignKey(
                    name: "FK_Calls_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Calls_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Calls_Users_CalleeId",
                    column: x => x.CalleeId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Calls_Users_CallerId",
                    column: x => x.CallerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Messages_CallId",
            table: "Messages",
            column: "CallId");

        migrationBuilder.CreateIndex(
            name: "IX_Calls_CalleeId_Status",
            table: "Calls",
            columns: new[] { "CalleeId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Calls_CallerId_Status",
            table: "Calls",
            columns: new[] { "CallerId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Calls_CompanyId",
            table: "Calls",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_Calls_ConversationId",
            table: "Calls",
            column: "ConversationId");

        migrationBuilder.AddForeignKey(
            name: "FK_Messages_Calls_CallId",
            table: "Messages",
            column: "CallId",
            principalTable: "Calls",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Messages_Calls_CallId",
            table: "Messages");

        migrationBuilder.DropTable(
            name: "Calls");

        migrationBuilder.DropIndex(
            name: "IX_Messages_CallId",
            table: "Messages");

        migrationBuilder.DropColumn(
            name: "CallId",
            table: "Messages");
    }
}
