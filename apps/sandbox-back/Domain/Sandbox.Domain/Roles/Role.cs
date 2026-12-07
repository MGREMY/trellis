using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sandbox.Domain.Common;

namespace Sandbox.Domain.Roles;

/// <summary>A set of permissions: its own, and those of the roles it includes.</summary>
public class Role : BaseEntity
{
    public required string Name { get; set; }

    /// <summary>Created by the Migrator, never changed nor deleted.</summary>
    public bool IsSystem { get; set; }

    public uint Version { get; set; }

    public virtual ICollection<RolePermission> Permissions { get; set; } = [];

    public virtual ICollection<RoleInclusion> Inclusions { get; set; } = [];

    public virtual ICollection<UserRole> Users { get; set; } = [];
}

/// <summary>Gives the permissions of a role to another one. There is never a cycle.</summary>
public class RoleInclusion
{
    public Guid RoleId { get; set; }

    public Guid IncludedRoleId { get; set; }
}

/// <summary>
///     A permission of a role. The key is not a foreign key: the catalog is the code, and the keys of a disabled module
///     are kept.
/// </summary>
public class RolePermission
{
    public Guid RoleId { get; set; }

    public required string Key { get; set; }
}

public class UserRole
{
    public Guid UserId { get; set; }

    public Guid RoleId { get; set; }
}

internal sealed class RoleConfiguration :
    IEntityTypeConfiguration<Role>,
    IEntityTypeConfiguration<RoleInclusion>,
    IEntityTypeConfiguration<RolePermission>,
    IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("role").AddBaseEntity();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        builder.Property(x => x.IsSystem).HasColumnName("is_system");
        builder.Property(x => x.Version).IsRowVersion();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasMany(x => x.Permissions).WithOne().HasForeignKey(x => x.RoleId);
        builder.HasMany(x => x.Inclusions).WithOne().HasForeignKey(x => x.RoleId);
        builder.HasMany(x => x.Users).WithOne().HasForeignKey(x => x.RoleId);
    }

    public void Configure(EntityTypeBuilder<RoleInclusion> builder)
    {
        builder.ToTable("role_inclusion").HasKey(x => new { x.RoleId, x.IncludedRoleId });
        builder.Property(x => x.RoleId).HasColumnName("role_id");
        builder.Property(x => x.IncludedRoleId).HasColumnName("included_role_id");
        builder.HasOne<Role>().WithMany().HasForeignKey(x => x.IncludedRoleId);
    }

    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permission").HasKey(x => new { x.RoleId, x.Key });
        builder.Property(x => x.RoleId).HasColumnName("role_id");
        builder.Property(x => x.Key).HasColumnName("key").HasMaxLength(200);
    }

    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_role").HasKey(x => new { x.UserId, x.RoleId });
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.RoleId).HasColumnName("role_id");
        builder.HasOne<Users.User>().WithMany().HasForeignKey(x => x.UserId);
    }
}
