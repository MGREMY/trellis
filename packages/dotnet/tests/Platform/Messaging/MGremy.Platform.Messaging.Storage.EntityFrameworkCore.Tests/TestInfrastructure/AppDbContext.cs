using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.TestInfrastructure;

/// <summary>The data of an application, saved with its messages.</summary>
public sealed class Note
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";
}

/// <summary>The DbContext of an application, with the messaging tables under their default names.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddMessagingTables();
    }
}

/// <summary>The messaging tables in a schema of their own, with another prefix: EF Core keeps one model per type.</summary>
public sealed class CustomTablesDbContext(DbContextOptions<CustomTablesDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddMessagingTables(o =>
        {
            o.Schema = "messaging";
            o.TablePrefix = "app_";
        });
    }
}
