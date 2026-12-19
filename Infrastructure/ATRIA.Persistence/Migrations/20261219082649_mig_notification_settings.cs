using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219082649_mig_notification_settings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "DesktopNotificationsEnabled",
            table: "Users",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "MeetingAlertsEnabled",
            table: "Users",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "MessageSoundEnabled",
            table: "Users",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "MuteDuringMeetings",
            table: "Users",
            type: "boolean",
            nullable: false,
            defaultValue: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DesktopNotificationsEnabled",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "MeetingAlertsEnabled",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "MessageSoundEnabled",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "MuteDuringMeetings",
            table: "Users");
    }
}
