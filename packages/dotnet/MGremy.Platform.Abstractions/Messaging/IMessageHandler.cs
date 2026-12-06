namespace MGremy.Platform.Abstractions.Messaging;

/// <summary>
///     Handles a message received from the bus.
/// </summary>
/// <typeparam name="T">The message type.</typeparam>
public interface IMessageHandler<in T>
    where T : class
{
    /// <summary>Handles a message. The handler must be idempotent: a message can be delivered more than once.</summary>
    /// <param name="message">The message.</param>
    /// <param name="ct">The cancellation token.</param>
    Task HandleAsync(T message, CancellationToken ct);
}
