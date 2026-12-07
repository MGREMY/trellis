using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sandbox.Domain.Notifications;

/// <summary>A notification of a user. The same notification sent to several users has one row for each of them.</summary>
public class Notification
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    /// <summary>The id of the module that published it.</summary>
    public required string Module { get; set; }

    public required string Type { get; set; }

    public JsonElement Payload { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ReadAt { get; set; }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notification").HasKey(x => new { x.Id, x.UserId });
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.Module).HasColumnName("module").HasMaxLength(100);
        builder.Property(x => x.Type).HasColumnName("type").HasMaxLength(100);
        builder.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.ReadAt).HasColumnName("read_at");
        builder.HasOne<Users.User>().WithMany().HasForeignKey(x => x.UserId);
        builder.HasIndex(x => new { x.UserId, x.CreatedAt });
    }
}
