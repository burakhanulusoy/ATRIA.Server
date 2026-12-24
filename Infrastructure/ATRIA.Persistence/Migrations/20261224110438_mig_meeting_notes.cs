using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224110438_mig_meeting_notes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MeetingNoteConsents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MeetingId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                NoticeVersion = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MeetingNoteConsents", x => x.Id);
                table.ForeignKey(
                    name: "FK_MeetingNoteConsents_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MeetingNoteConsents_Meetings_MeetingId",
                    column: x => x.MeetingId,
                    principalTable: "Meetings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MeetingNoteConsents_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MeetingNoteSessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MeetingId = table.Column<Guid>(type: "uuid", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                StoppedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                StopReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Round = table.Column<int>(type: "integer", nullable: false),
                ContinueAskedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MeetingNoteSessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_MeetingNoteSessions_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MeetingNoteSessions_Meetings_MeetingId",
                    column: x => x.MeetingId,
                    principalTable: "Meetings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteConsents_CompanyId",
            table: "MeetingNoteConsents",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteConsents_CreatedAt",
            table: "MeetingNoteConsents",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteConsents_MeetingId_UserId",
            table: "MeetingNoteConsents",
            columns: new[] { "MeetingId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteConsents_UserId",
            table: "MeetingNoteConsents",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteSessions_CompanyId",
            table: "MeetingNoteSessions",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_MeetingNoteSessions_MeetingId",
            table: "MeetingNoteSessions",
            column: "MeetingId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MeetingNoteConsents");

        migrationBuilder.DropTable(
            name: "MeetingNoteSessions");
    }
}
