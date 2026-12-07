using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sandbox.Domain.Migrations;

/// <inheritdoc />
public partial class _20261207060634_Initial : global::Sandbox.Domain.SqlScriptMigrations.SqlScriptMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "blogs");

        migrationBuilder.EnsureSchema(
            name: "notifications");

        migrationBuilder.EnsureSchema(
            name: "posts");

        migrationBuilder.EnsureSchema(
            name: "roles");

        migrationBuilder.EnsureSchema(
            name: "users");

        migrationBuilder.CreateTable(
            name: "blog",
            schema: "blogs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_blog", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "role",
            schema: "roles",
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
            schema: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                auth_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                user_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                has_been_modified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                deleted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "post",
            schema: "posts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                blog_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_post", x => x.id);
                table.ForeignKey(
                    name: "FK_post_blog_blog_id",
                    column: x => x.blog_id,
                    principalSchema: "blogs",
                    principalTable: "blog",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "role_inclusion",
            schema: "roles",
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
                    principalSchema: "roles",
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_role_inclusion_role_role_id",
                    column: x => x.role_id,
                    principalSchema: "roles",
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "role_permission",
            schema: "roles",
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
                    principalSchema: "roles",
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "notification",
            schema: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                module = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                payload = table.Column<JsonElement>(type: "jsonb", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_notification", x => new { x.id, x.user_id });
                table.ForeignKey(
                    name: "FK_notification_user_user_id",
                    column: x => x.user_id,
                    principalSchema: "users",
                    principalTable: "user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_role",
            schema: "roles",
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
                    principalSchema: "roles",
                    principalTable: "role",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_user_role_user_user_id",
                    column: x => x.user_id,
                    principalSchema: "users",
                    principalTable: "user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_blog_name",
            schema: "blogs",
            table: "blog",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_notification_user_id_created_at",
            schema: "notifications",
            table: "notification",
            columns: new[] { "user_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "IX_post_blog_id",
            schema: "posts",
            table: "post",
            column: "blog_id");

        migrationBuilder.CreateIndex(
            name: "IX_role_name",
            schema: "roles",
            table: "role",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_role_inclusion_included_role_id",
            schema: "roles",
            table: "role_inclusion",
            column: "included_role_id");

        migrationBuilder.CreateIndex(
            name: "IX_user_auth_id",
            schema: "users",
            table: "user",
            column: "auth_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_user_is_deleted",
            schema: "users",
            table: "user",
            column: "is_deleted");

        migrationBuilder.CreateIndex(
            name: "IX_user_role_role_id",
            schema: "roles",
            table: "user_role",
            column: "role_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "notification",
            schema: "notifications");

        migrationBuilder.DropTable(
            name: "post",
            schema: "posts");

        migrationBuilder.DropTable(
            name: "role_inclusion",
            schema: "roles");

        migrationBuilder.DropTable(
            name: "role_permission",
            schema: "roles");

        migrationBuilder.DropTable(
            name: "user_role",
            schema: "roles");

        migrationBuilder.DropTable(
            name: "blog",
            schema: "blogs");

        migrationBuilder.DropTable(
            name: "role",
            schema: "roles");

        migrationBuilder.DropTable(
            name: "user",
            schema: "users");
    }
}
