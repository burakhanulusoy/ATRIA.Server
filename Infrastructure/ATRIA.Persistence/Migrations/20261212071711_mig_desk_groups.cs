using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212071711_mig_desk_groups : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "DeskGroupId",
            table: "Users",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "DeskIndex",
            table: "Users",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "DeskGroups",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DepartmentId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                DeskCount = table.Column<int>(type: "integer", nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DeskGroups", x => x.Id);
                table.ForeignKey(
                    name: "FK_DeskGroups_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_DeskGroups_Departments_DepartmentId",
                    column: x => x.DepartmentId,
                    principalTable: "Departments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Users_DeskGroupId_DeskIndex",
            table: "Users",
            columns: new[] { "DeskGroupId", "DeskIndex" },
            unique: true,
            filter: "\"DeskGroupId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_DeskGroups_CompanyId",
            table: "DeskGroups",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_DeskGroups_DepartmentId_SortOrder",
            table: "DeskGroups",
            columns: new[] { "DepartmentId", "SortOrder" });

        migrationBuilder.AddForeignKey(
            name: "FK_Users_DeskGroups_DeskGroupId",
            table: "Users",
            column: "DeskGroupId",
            principalTable: "DeskGroups",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Users_DeskGroups_DeskGroupId",
            table: "Users");

        migrationBuilder.DropTable(
            name: "DeskGroups");

        migrationBuilder.DropIndex(
            name: "IX_Users_DeskGroupId_DeskIndex",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "DeskGroupId",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "DeskIndex",
            table: "Users");
    }
}
