using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MGremy.Platform.EntityFrameworkCore.Tests.TestInfrastructure
{
    public sealed class MigrationsContext(DbContextOptions<MigrationsContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Item>().ToTable("items");
        }
    }

    public sealed class Item
    {
        public Guid Id { get; set; }
    }

    [DbContext(typeof(MigrationsContext))]
    [Migration("20260101000000_CreateItems")]
    public sealed class CreateItems : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "items",
                columns: table => new { Id = table.Column<Guid>(nullable: false) },
                constraints: table => table.PrimaryKey("PK_items", x => x.Id));
        }
    }

    [DbContext(typeof(MigrationsContext))]
    [Migration("20260102000000_AddItemsIndex")]
    public sealed class AddItemsIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("SELECT 1");
        }
    }
}
