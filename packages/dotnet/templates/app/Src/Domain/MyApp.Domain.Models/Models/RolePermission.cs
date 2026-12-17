using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models;

/// <summary>
///     A permission of a role. The key is not a foreign key: the modules define the permissions in their code, and the
///     ones of a disabled module are kept.
/// </summary>
[EntityTypeConfiguration<RolePermissionEntityConfiguration, RolePermission>]
public class RolePermission
{
    public required Guid RoleId { get; set; }
    public required string Key { get; set; }
}

internal sealed class RolePermissionEntityConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder
            .ToTable("role_permission")
            .HasKey(x => new { x.RoleId, x.Key });

        builder
            .Property(x => x.RoleId)
            .HasColumnName("role_id");

        builder
            .Property(x => x.Key)
            .HasColumnName("key")
            .HasMaxLength(200);
    }
}
