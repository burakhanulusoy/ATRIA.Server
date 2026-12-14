using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214152536_mig_meeting_tasks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CancelRequestReason",
            table: "WorkTasks",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "MeetingId",
            table: "WorkTasks",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MeetingState",
            table: "WorkTasks",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RejectionReason",
            table: "WorkTasks",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ReleasedAt",
            table: "WorkTasks",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "WorkTaskHistories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                ActorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkTaskHistories", x => x.Id);
                table.ForeignKey(
                    name: "FK_WorkTaskHistories_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_WorkTaskHistories_Users_ActorId",
                    column: x => x.ActorId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_WorkTaskHistories_WorkTasks_WorkTaskId",
                    column: x => x.WorkTaskId,
                    principalTable: "WorkTasks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WorkTasks_MeetingId",
            table: "WorkTasks",
            column: "MeetingId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkTaskHistories_ActorId",
            table: "WorkTaskHistories",
            column: "ActorId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkTaskHistories_CompanyId",
            table: "WorkTaskHistories",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkTaskHistories_WorkTaskId",
            table: "WorkTaskHistories",
            column: "WorkTaskId");

        migrationBuilder.AddForeignKey(
            name: "FK_WorkTasks_Meetings_MeetingId",
            table: "WorkTasks",
            column: "MeetingId",
            principalTable: "Meetings",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_WorkTasks_Meetings_MeetingId",
            table: "WorkTasks");

        migrationBuilder.DropTable(
            name: "WorkTaskHistories");

        migrationBuilder.DropIndex(
            name: "IX_WorkTasks_MeetingId",
            table: "WorkTasks");

        migrationBuilder.DropColumn(
            name: "CancelRequestReason",
            table: "WorkTasks");

        migrationBuilder.DropColumn(
            name: "MeetingId",
            table: "WorkTasks");

        migrationBuilder.DropColumn(
            name: "MeetingState",
            table: "WorkTasks");

        migrationBuilder.DropColumn(
            name: "RejectionReason",
            table: "WorkTasks");

        migrationBuilder.DropColumn(
            name: "ReleasedAt",
            table: "WorkTasks");
    }
}
