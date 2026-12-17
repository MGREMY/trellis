using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models;

/// <summary>Gives a role to a user.</summary>
[EntityTypeConfiguration<UserRoleEntityConfiguration, UserRole>]
public class UserRole
{
    public required Guid UserId { get; set; }
    public required Guid RoleId { get; set; }
}

internal sealed class UserRoleEntityConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder
            .ToTable("user_role")
            .HasKey(x => new { x.UserId, x.RoleId });

        builder
            .Property(x => x.UserId)
            .HasColumnName("user_id");

        builder
            .Property(x => x.RoleId)
            .HasColumnName("role_id");

        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId);
    }
}
