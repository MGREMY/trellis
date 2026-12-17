using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;

/// <summary>
///     A row of the inbox: a message a queue has handled. The key is the message and the queue together, since several
///     modules handle the same message, each one from its own queue.
/// </summary>
/// <remarks>Public and not sealed for the same reason as <see cref="OutboxMessage" />.</remarks>
public class InboxMessage
{
    /// <summary>Gets or sets the identifier of the message.</summary>
    public Guid MessageId { get; set; }

    /// <summary>Gets or sets the queue that handled the message.</summary>
    public string Queue { get; set; } = string.Empty;

    /// <summary>Gets or sets when the message was handled.</summary>
    public DateTimeOffset HandledAt { get; set; }
}

internal sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    private readonly MessagingTablesOption _option;

    public InboxMessageConfiguration(MessagingTablesOption option)
    {
        _option = option;
    }

    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable(_option.TablePrefix + EntityFrameworkCoreConstants.InboxTable, _option.Schema);

        // The key is what stops two Workers from both committing the same message for the same queue
        builder.HasKey(x => new { x.MessageId, x.Queue });
        builder.Property(x => x.Queue).HasMaxLength(EntityFrameworkCoreConstants.NameMaxLength);

        // The cleaning deletes by date
        builder.HasIndex(x => x.HandledAt);
    }
}
