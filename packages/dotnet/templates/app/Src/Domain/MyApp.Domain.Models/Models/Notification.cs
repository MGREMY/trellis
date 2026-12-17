using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models;

/// <summary>
///     A notification of a user. One sent to several users has the same id for all of them, with a row for each one.
/// </summary>
[EntityTypeConfiguration<NotificationEntityConfiguration, Notification>]
public class Notification
{
    public required Guid Id { get; set; }
    public required Guid UserId { get; set; }

    /// <summary>Id of the module that published it.</summary>
    public required string Module { get; set; }

    public required string Type { get; set; }

    /// <summary>The data of the notification, never a text: the front writes it, in the language of the user.</summary>
    public required JsonElement Payload { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

internal sealed class NotificationEntityConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder
            .ToTable("notification")
            .HasKey(x => new { x.Id, x.UserId });

        builder
            .Property(x => x.Id)
            .HasColumnName("id");

        builder
            .Property(x => x.UserId)
            .HasColumnName("user_id");

        builder
            .Property(x => x.Module)
            .HasColumnName("module")
            .HasMaxLength(100)
            .IsRequired();

        builder
            .Property(x => x.Type)
            .HasColumnName("type")
            .HasMaxLength(100)
            .IsRequired();

        builder
            .Property(x => x.Payload)
            .HasColumnName("payload")
            // A text for any database, not the JSON type of one of them
            .HasConversion(x => x.GetRawText(), x => JsonElement.Parse(x, default))
            .IsRequired();

        builder
            .Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder
            .Property(x => x.ReadAt)
            .HasColumnName("read_at")
            .IsRequired(false);

        builder
            .HasIndex(x => new { x.UserId, x.CreatedAt });

        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId);
    }
}
