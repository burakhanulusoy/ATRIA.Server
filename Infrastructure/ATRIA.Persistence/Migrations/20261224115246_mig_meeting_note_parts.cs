using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224115246_mig_meeting_note_parts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "HasLostSpeech",
            table: "MeetingNoteSessions",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "MeetingNoteParts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MeetingId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                PartId = table.Column<Guid>(type: "uuid", nullable: false),
                SpokenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Seconds = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                AttemptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Text = table.Column<string>(type: "text", nullable: true),
                IsUnclear = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MeetingNoteParts", x => x.Id);
                table.ForeignKey(
                    name: "FK_MeetingNoteParts_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MeetingNoteParts_Meetings_MeetingId",
                    column: x => x.MeetingId,
                    principalTable: "Meetings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MeetingNoteParts_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteParts_CompanyId",
            table: "MeetingNoteParts",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteParts_CreatedAt",
            table: "MeetingNoteParts",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteParts_MeetingId_UserId_PartId",
            table: "MeetingNoteParts",
            columns: new[] { "MeetingId", "UserId", "PartId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteParts_UserId",
            table: "MeetingNoteParts",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MeetingNoteParts");

        migrationBuilder.DropColumn(
            name: "HasLostSpeech",
            table: "MeetingNoteSessions");
    }
}
