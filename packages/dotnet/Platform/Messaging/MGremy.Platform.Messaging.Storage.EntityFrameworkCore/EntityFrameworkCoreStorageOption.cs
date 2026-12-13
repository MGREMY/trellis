namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore;

/// <summary>
///     How the messaging uses the tables of the DbContext.
/// </summary>
public sealed class EntityFrameworkCoreStorageOption
{
    /// <summary>Gets or sets what becomes of a message of the outbox once it is sent.</summary>
    public OutboxCleanup OutboxCleanup { get; set; } = OutboxCleanup.Delete;
}
