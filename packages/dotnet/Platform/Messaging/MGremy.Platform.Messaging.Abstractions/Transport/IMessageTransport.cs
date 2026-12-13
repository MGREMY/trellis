using MGremy.Platform.Messaging.Abstractions.Messages;

namespace MGremy.Platform.Messaging.Abstractions.Transport;

/// <summary>
///     The broker: sends the messages of the outbox, and delivers those of a queue.
/// </summary>
public interface IMessageTransport
{
    /// <summary>Sends a message to every queue subscribed to its name.</summary>
    /// <param name="message">The message.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the broker has the message.</returns>
    Task SendAsync(OutgoingMessage message, CancellationToken ct);

    /// <summary>
    ///     Delivers the messages of a queue, creating the queue when it does not exist. A message is removed from the
    ///     queue when <paramref name="onMessage" /> succeeds, and moved to the error queue of the queue when it throws.
    ///     A message not answered, because the process stopped, is delivered again.
    /// </summary>
    /// <param name="subscription">The queue.</param>
    /// <param name="onMessage">Handles a message.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>An object that stops the delivery when disposed.</returns>
    Task<IAsyncDisposable> SubscribeAsync(
        QueueSubscription subscription,
        Func<IncomingMessage, CancellationToken, Task> onMessage,
        CancellationToken ct);
}
