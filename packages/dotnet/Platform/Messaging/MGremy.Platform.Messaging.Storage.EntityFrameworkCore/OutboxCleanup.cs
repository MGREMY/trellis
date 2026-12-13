namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore;

/// <summary>
///     What becomes of a message of the outbox once it is sent.
/// </summary>
public enum OutboxCleanup
{
    /// <summary>The message is deleted.</summary>
    Delete,

    /// <summary>The message is kept, with the date it was sent: the application deletes it when it wants.</summary>
    Keep,
}
