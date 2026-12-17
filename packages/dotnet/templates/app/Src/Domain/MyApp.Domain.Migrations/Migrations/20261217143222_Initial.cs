using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyApp.Domain.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261217143222_Initial : global::MyApp.Domain.Migrations.SqlScriptMigrations.SqlScriptMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "messaging_inbox",
            columns: table => new
            {
                MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                Queue = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                HandledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_messaging_inbox", x => new { x.MessageId, x.Queue });
            });

        migrationBuilder.CreateTable(
            name: "messaging_outbox",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ModuleId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Body = table.Column<string>(type: "text", nullable: false),
                InitiatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                TraceParent = table.Column<string>(type: "character varying(55)", maxLength: 55, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ClaimedBy = table.Column<Guid>(type: "uuid", nullable: true),
                ClaimedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_messaging_outbox", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "role",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                is_system = table.Column<bool>(type: "boolean", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_role", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "user",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                auth_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                user_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                has_been_modified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "role_inclusion",
            columns: table => new
            {
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                included_role_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_role_inclusion", x => new { x.role_id, x.included_role_id });
                table.ForeignKey(
                    name: "FK_role_inclusion_role_included_role_id",
                    column: x => x.included_role_id,
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_role_inclusion_role_role_id",
                    column: x => x.role_id,
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "role_permission",
            columns: table => new
            {
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_role_permission", x => new { x.role_id, x.key });
                table.ForeignKey(
                    name: "FK_role_permission_role_role_id",
                    column: x => x.role_id,
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "notification",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                module = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                payload = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_notification", x => new { x.id, x.user_id });
                table.ForeignKey(
                    name: "FK_notification_user_user_id",
                    column: x => x.user_id,
                    principalTable: "user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_role",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_role", x => new { x.user_id, x.role_id });
                table.ForeignKey(
                    name: "FK_user_role_role_role_id",
                    column: x => x.role_id,
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_user_role_user_user_id",
                    column: x => x.user_id,
                    principalTable: "user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_messaging_inbox_HandledAt",
            table: "messaging_inbox",
            column: "HandledAt");

        migrationBuilder.CreateIndex(
            name: "IX_messaging_outbox_SentAt_CreatedAt",
            table: "messaging_outbox",
            columns: new[] { "SentAt", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_notification_user_id_created_at",
            table: "notification",
            columns: new[] { "user_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "IX_role_name",
            table: "role",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_role_inclusion_included_role_id",
            table: "role_inclusion",
            column: "included_role_id");

        migrationBuilder.CreateIndex(
            name: "IX_user_auth_id",
            table: "user",
            column: "auth_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_user_is_deleted",
            table: "user",
            column: "is_deleted");

        migrationBuilder.CreateIndex(
            name: "IX_user_role_role_id",
            table: "user_role",
            column: "role_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "messaging_inbox");

        migrationBuilder.DropTable(
            name: "messaging_outbox");

        migrationBuilder.DropTable(
            name: "notification");

        migrationBuilder.DropTable(
            name: "role_inclusion");

        migrationBuilder.DropTable(
            name: "role_permission");

        migrationBuilder.DropTable(
            name: "user_role");

        migrationBuilder.DropTable(
            name: "role");

        migrationBuilder.DropTable(
            name: "user");
    }
}
