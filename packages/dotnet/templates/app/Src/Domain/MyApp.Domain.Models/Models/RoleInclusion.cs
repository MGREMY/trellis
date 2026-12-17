using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models;

/// <summary>Gives the permissions of a role to another one.</summary>
[EntityTypeConfiguration<RoleInclusionEntityConfiguration, RoleInclusion>]
public class RoleInclusion
{
    public required Guid RoleId { get; set; }
    public required Guid IncludedRoleId { get; set; }
}

internal sealed class RoleInclusionEntityConfiguration : IEntityTypeConfiguration<RoleInclusion>
{
    public void Configure(EntityTypeBuilder<RoleInclusion> builder)
    {
        builder
            .ToTable("role_inclusion")
            .HasKey(x => new { x.RoleId, x.IncludedRoleId });

        builder
            .Property(x => x.RoleId)
            .HasColumnName("role_id");

        builder
            .Property(x => x.IncludedRoleId)
            .HasColumnName("included_role_id");

        builder
            .HasOne<Role>()
            .WithMany()
            .HasForeignKey(x => x.IncludedRoleId);
    }
}
