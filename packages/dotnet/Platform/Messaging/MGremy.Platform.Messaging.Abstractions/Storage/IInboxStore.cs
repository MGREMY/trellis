namespace MGremy.Platform.Messaging.Abstractions.Storage;

/// <summary>
///     The messages already handled by each queue, so that a message delivered twice is handled once.
/// </summary>
public interface IInboxStore
{
    /// <summary>
    ///     Runs the handling of a message in one transaction, then saves and commits it: the inbox, the changes of the
    ///     handler and the messages it publishes are committed together, or not at all.
    /// </summary>
    /// <remarks>
    ///     The operation can be run again from the start when the database fails for a moment, so it must not depend on
    ///     what a previous run did.
    /// </remarks>
    /// <param name="operation">The handling of the message.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the handling is committed.</returns>
    Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken ct);

    /// <summary>
    ///     Records that a queue handles a message, inside <see cref="ExecuteAsync" />. Two Workers handling the same
    ///     message at the same time cannot both commit it.
    /// </summary>
    /// <param name="messageId">The identifier of the message.</param>
    /// <param name="queue">The queue the message was received from.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><c>false</c> when the queue already handled the message: nothing must be done.</returns>
    Task<bool> TryAddAsync(Guid messageId, string queue, CancellationToken ct);

    /// <summary>Forgets the messages handled before a date.</summary>
    /// <param name="handledBefore">The date before which the messages are forgotten.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the messages are forgotten.</returns>
    Task CleanAsync(DateTimeOffset handledBefore, CancellationToken ct);
}
