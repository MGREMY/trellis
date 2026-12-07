using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sandbox.Domain.Common;

namespace Sandbox.Domain.Users;

public class User : BaseEntity, ICreatedAt, ISoftDeletable
{
    /// <summary>The <c>sub</c> of the identity provider. Everything else references <see cref="BaseEntity.Id" />.</summary>
    public required string AuthId { get; set; }

    public required string UserName { get; set; }

    public required string Email { get; set; }

    public uint Version { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public bool HasBeenModified { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAtUtc { get; set; }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("user").AddBaseEntity().AddCreatedAt().AddSoftDeletion();
        builder.Property(x => x.AuthId).HasColumnName("auth_id").HasMaxLength(200);
        builder.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(200);
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(255);
        builder.Property(x => x.Version).IsRowVersion();
        builder.HasIndex(x => x.AuthId).IsUnique();
    }
}
