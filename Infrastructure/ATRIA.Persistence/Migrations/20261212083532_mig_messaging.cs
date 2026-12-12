using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212083532_mig_messaging : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Conversations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                DepartmentId = table.Column<Guid>(type: "uuid", nullable: true),
                DirectKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                LastMessageAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Conversations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Conversations_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Conversations_Departments_DepartmentId",
                    column: x => x.DepartmentId,
                    principalTable: "Departments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ConversationMembers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                LastReadSequence = table.Column<long>(type: "bigint", nullable: false),
                ClearedBeforeSequence = table.Column<long>(type: "bigint", nullable: false),
                IsHidden = table.Column<bool>(type: "boolean", nullable: false),
                IsMuted = table.Column<bool>(type: "boolean", nullable: false),
                IsPinned = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConversationMembers", x => x.Id);
                table.ForeignKey(
                    name: "FK_ConversationMembers_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ConversationMembers_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ConversationMembers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Messages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                Sequence = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                SenderId = table.Column<Guid>(type: "uuid", nullable: true),
                Content = table.Column<string>(type: "text", nullable: false),
                IsEncrypted = table.Column<bool>(type: "boolean", nullable: false),
                ReplyToMessageId = table.Column<Guid>(type: "uuid", nullable: true),
                EditedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RemovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RemovedById = table.Column<Guid>(type: "uuid", nullable: true),
                PinnedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                PinnedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Messages", x => x.Id);
                table.ForeignKey(
                    name: "FK_Messages_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Messages_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Messages_Messages_ReplyToMessageId",
                    column: x => x.ReplyToMessageId,
                    principalTable: "Messages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Messages_Users_SenderId",
                    column: x => x.SenderId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ConversationMembers_CompanyId",
            table: "ConversationMembers",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_ConversationMembers_ConversationId_UserId",
            table: "ConversationMembers",
            columns: new[] { "ConversationId", "UserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ConversationMembers_UserId",
            table: "ConversationMembers",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_CompanyId_DepartmentId",
            table: "Conversations",
            columns: new[] { "CompanyId", "DepartmentId" },
            unique: true,
            filter: "\"Type\" = 'DepartmentChannel' AND \"IsDeleted\" = false");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_CompanyId_DirectKey",
            table: "Conversations",
            columns: new[] { "CompanyId", "DirectKey" },
            unique: true,
            filter: "\"DirectKey\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_CompanyId_Type",
            table: "Conversations",
            columns: new[] { "CompanyId", "Type" },
            unique: true,
            filter: "\"Type\" = 'CompanyChannel' AND \"IsDeleted\" = false");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_DepartmentId",
            table: "Conversations",
            column: "DepartmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_CompanyId",
            table: "Messages",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ConversationId_Sequence",
            table: "Messages",
            columns: new[] { "ConversationId", "Sequence" });

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ReplyToMessageId",
            table: "Messages",
            column: "ReplyToMessageId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_SenderId",
            table: "Messages",
            column: "SenderId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ConversationMembers");

        migrationBuilder.DropTable(
            name: "Messages");

        migrationBuilder.DropTable(
            name: "Conversations");
    }
}
