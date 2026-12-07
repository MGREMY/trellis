using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;

/// <summary>The data of the application: the name of an item is unique, its version a concurrency token.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Item>(x =>
        {
            x.ToTable("items");
            x.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
            x.Property(i => i.Name).HasColumnName("name");
            x.Property(i => i.Version).HasColumnName("version").IsConcurrencyToken();
        });
    }
}

public sealed class Item
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public int Version { get; set; }
}
