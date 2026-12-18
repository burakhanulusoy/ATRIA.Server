using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261218195741_mig_account_secured : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "SecuredAt",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ContextDevice",
            table: "SecurityTokens",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<IPAddress>(
            name: "ContextIpAddress",
            table: "SecurityTokens",
            type: "inet",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ContextOccurredAt",
            table: "SecurityTokens",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ContextTitle",
            table: "SecurityTokens",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SecuredAt",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "ContextDevice",
            table: "SecurityTokens");

        migrationBuilder.DropColumn(
            name: "ContextIpAddress",
            table: "SecurityTokens");

        migrationBuilder.DropColumn(
            name: "ContextOccurredAt",
            table: "SecurityTokens");

        migrationBuilder.DropColumn(
            name: "ContextTitle",
            table: "SecurityTokens");
    }
}
