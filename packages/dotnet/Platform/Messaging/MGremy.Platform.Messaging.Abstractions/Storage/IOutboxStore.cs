using MGremy.Platform.Messaging.Abstractions.Messages;

namespace MGremy.Platform.Messaging.Abstractions.Storage;

/// <summary>
///     The messages waiting to be sent. Several Workers read it at the same time: each message is claimed by one of them
///     for a while, and claimed again by another one if it was not sent by then.
/// </summary>
public interface IOutboxStore
{
    /// <summary>
    ///     Adds a message to the current unit of work of the caller: it is saved with the other changes of the caller,
    ///     and never if they are not.
    /// </summary>
    /// <param name="message">The message.</param>
    void Add(OutgoingMessage message);

    /// <summary>Saves a message now, apart from any change the caller has not saved yet.</summary>
    /// <param name="message">The message.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the message is saved.</returns>
    Task AddNowAsync(OutgoingMessage message, CancellationToken ct);

    /// <summary>
    ///     Claims the oldest messages that nobody claimed, or whose claim has expired, so that no other Worker sends them
    ///     until <paramref name="claimedUntil" />.
    /// </summary>
    /// <param name="batchSize">The most messages to claim.</param>
    /// <param name="claimedUntil">When the claim expires, if the messages were not sent by then.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The claimed messages, oldest first.</returns>
    Task<IReadOnlyList<OutgoingMessage>> ClaimAsync(int batchSize, DateTimeOffset claimedUntil, CancellationToken ct);

    /// <summary>Records that messages were sent: they are never claimed again.</summary>
    /// <param name="ids">The identifiers of the sent messages.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the messages are recorded as sent.</returns>
    Task CompleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
}
