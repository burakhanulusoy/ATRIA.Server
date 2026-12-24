using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224153743_mig_meeting_summary_edit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "EditedAt",
            table: "MeetingSummaries",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "EditedById",
            table: "MeetingSummaries",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "MeetingSummaries",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<DateTime>(
            name: "SummarySharedAt",
            table: "MeetingParticipants",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_MeetingSummaries_EditedById",
            table: "MeetingSummaries",
            column: "EditedById");

        migrationBuilder.AddForeignKey(
            name: "FK_MeetingSummaries_Users_EditedById",
            table: "MeetingSummaries",
            column: "EditedById",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_MeetingSummaries_Users_EditedById",
            table: "MeetingSummaries");

        migrationBuilder.DropIndex(
            name: "IX_MeetingSummaries_EditedById",
            table: "MeetingSummaries");

        migrationBuilder.DropColumn(
            name: "EditedAt",
            table: "MeetingSummaries");

        migrationBuilder.DropColumn(
            name: "EditedById",
            table: "MeetingSummaries");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "MeetingSummaries");

        migrationBuilder.DropColumn(
            name: "SummarySharedAt",
            table: "MeetingParticipants");
    }
}
