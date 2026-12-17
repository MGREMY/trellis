using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyApp.Domain.Models.Models.Interface;

namespace MyApp.Domain.Models.Models;

[EntityTypeConfiguration<UserEntityConfiguration, User>]
public class User : BaseEntity, ICreatedAt, ISoftDeletable, IVersioned
{
    /// <summary>Id of the user in the identity provider (<c>sub</c> of the token).</summary>
    public required string AuthId { get; set; }

    public required string UserName { get; set; }
    public required string Email { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public bool HasBeenModified { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public uint Version { get; set; }
}

internal sealed class UserEntityConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder
            .ToTable("user")
            .AddBaseEntity()
            .AddCreatedAt()
            .AddSoftDeletion()
            .AddVersion();

        builder
            .Property(x => x.AuthId)
            .HasColumnName("auth_id")
            .HasMaxLength(200)
            .ValueGeneratedNever()
            .IsRequired();

        builder
            .Property(x => x.UserName)
            .HasColumnName("user_name")
            .HasMaxLength(200)
            .IsRequired();

        builder
            .Property(x => x.Email)
            .HasColumnName("email")
            .HasMaxLength(255)
            .IsRequired();

        builder
            .HasIndex(x => x.AuthId)
            .IsUnique();
    }
}
