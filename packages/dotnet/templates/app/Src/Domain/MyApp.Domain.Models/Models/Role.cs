using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyApp.Domain.Models.Models.Interface;

namespace MyApp.Domain.Models.Models;

/// <summary>A set of permissions: its own, and the ones of the roles it includes.</summary>
[EntityTypeConfiguration<RoleEntityConfiguration, Role>]
public class Role : BaseEntity, IVersioned
{
    public required string Name { get; set; }

    /// <summary>Created by the Migrator, never changed nor deleted.</summary>
    public required bool IsSystem { get; set; }

    public virtual ICollection<RolePermission> Permissions { get; set; } = [];
    public virtual ICollection<RoleInclusion> Inclusions { get; set; } = [];
    public virtual ICollection<UserRole> Users { get; set; } = [];

    public uint Version { get; set; }
}

internal sealed class RoleEntityConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder
            .ToTable("role")
            .AddBaseEntity()
            .AddVersion();

        builder
            .Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder
            .Property(x => x.IsSystem)
            .HasColumnName("is_system")
            .IsRequired();

        builder
            .HasIndex(x => x.Name)
            .IsUnique();

        builder
            .HasMany(x => x.Permissions)
            .WithOne()
            .HasForeignKey(x => x.RoleId);

        builder
            .HasMany(x => x.Inclusions)
            .WithOne()
            .HasForeignKey(x => x.RoleId);

        builder
            .HasMany(x => x.Users)
            .WithOne()
            .HasForeignKey(x => x.RoleId);
    }
}
