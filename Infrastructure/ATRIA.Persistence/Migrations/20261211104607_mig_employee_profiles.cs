using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211104607_mig_employee_profiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "LoginName",
            table: "Users",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.CreateTable(
            name: "EmployeeDocuments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                StorageKey = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                UploadedById = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmployeeDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_EmployeeDocuments_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EmployeeDocuments_Users_UploadedById",
                    column: x => x.UploadedById,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EmployeeDocuments_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "EmployeeProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                NationalId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                EmergencyContactName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                EmergencyContactRelation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                EmergencyContactPhone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                WorkType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                ContractType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                ContractEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                AnnualLeaveDays = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmployeeProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_EmployeeProfiles_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EmployeeProfiles_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeDocuments_CompanyId",
            table: "EmployeeDocuments",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeDocuments_UploadedById",
            table: "EmployeeDocuments",
            column: "UploadedById");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeDocuments_UserId_Type_IsCurrent",
            table: "EmployeeDocuments",
            columns: new[] { "UserId", "Type", "IsCurrent" });

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeProfiles_CompanyId_NationalId",
            table: "EmployeeProfiles",
            columns: new[] { "CompanyId", "NationalId" },
            unique: true,
            filter: "\"NationalId\" IS NOT NULL AND \"IsDeleted\" = false");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeProfiles_UserId",
            table: "EmployeeProfiles",
            column: "UserId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmployeeDocuments");

        migrationBuilder.DropTable(
            name: "EmployeeProfiles");

        migrationBuilder.AlterColumn<string>(
            name: "LoginName",
            table: "Users",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100,
            oldNullable: true);
    }
}
