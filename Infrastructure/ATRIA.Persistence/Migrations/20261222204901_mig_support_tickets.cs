using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ATRIA.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222204901_mig_support_tickets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupportTickets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Number = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                OpenedById = table.Column<Guid>(type: "uuid", nullable: true),
                OpenedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                OpenedByRole = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                Topic = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastActivityAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                WaitingSince = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                FirstRepliedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                HasUnreadReply = table.Column<bool>(type: "boolean", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportTickets", x => x.Id);
                table.ForeignKey(
                    name: "FK_SupportTickets_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SupportTickets_Users_OpenedById",
                    column: x => x.OpenedById,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SupportMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TicketId = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                AuthorId = table.Column<Guid>(type: "uuid", nullable: true),
                AuthorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                AuthorTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                EncryptedContent = table.Column<string>(type: "text", nullable: false),
                SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_SupportMessages_SupportTickets_TicketId",
                    column: x => x.TicketId,
                    principalTable: "SupportTickets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SupportMessages_Users_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SupportAttachments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                StorageKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportAttachments", x => x.Id);
                table.ForeignKey(
                    name: "FK_SupportAttachments_SupportMessages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "SupportMessages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SupportAttachments_MessageId",
            table: "SupportAttachments",
            column: "MessageId");

        migrationBuilder.CreateIndex(
            name: "IX_SupportMessages_AuthorId",
            table: "SupportMessages",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_SupportMessages_TicketId_SentAt",
            table: "SupportMessages",
            columns: new[] { "TicketId", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SupportTickets_CompanyId_LastActivityAt",
            table: "SupportTickets",
            columns: new[] { "CompanyId", "LastActivityAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SupportTickets_Number",
            table: "SupportTickets",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SupportTickets_OpenedById",
            table: "SupportTickets",
            column: "OpenedById");

        migrationBuilder.CreateIndex(
            name: "IX_SupportTickets_Status_WaitingSince",
            table: "SupportTickets",
            columns: new[] { "Status", "WaitingSince" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SupportAttachments");

        migrationBuilder.DropTable(
            name: "SupportMessages");

        migrationBuilder.DropTable(
            name: "SupportTickets");
    }
}
