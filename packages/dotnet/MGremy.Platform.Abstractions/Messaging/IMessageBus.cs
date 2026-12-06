namespace MGremy.Platform.Abstractions.Messaging;

/// <summary>
///     Sends messages to other modules. A message is part of the caller's current EF Core unit of work: it is sent
///     only once that unit of work is committed, and never if it is not.
/// </summary>
public interface IMessageBus
{
    /// <summary>Publishes an event, which every module interested in it receives.</summary>
    /// <typeparam name="T">The event type.</typeparam>
    /// <param name="message">The event.</param>
    /// <param name="ct">The cancellation token.</param>
    Task PublishAsync<T>(T message, CancellationToken ct = default)
        where T : class;

    /// <summary>Sends a command to the module that handles it.</summary>
    /// <typeparam name="T">The command type.</typeparam>
    /// <param name="command">The command.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <exception cref="InvalidOperationException">The module that handles the command is not active.</exception>
    Task SendAsync<T>(T command, CancellationToken ct = default)
        where T : class;
}
