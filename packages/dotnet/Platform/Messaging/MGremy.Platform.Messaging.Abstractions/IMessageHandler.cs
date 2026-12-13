namespace MGremy.Platform.Messaging.Abstractions;

/// <summary>
///     Handles a message received from the bus.
/// </summary>
/// <typeparam name="T">The message type.</typeparam>
public interface IMessageHandler<in T>
  where T : class
{
    /// <summary>
    ///     Handles a message, once per module: a message delivered again is ignored.
    /// </summary>
    /// <remarks>
    ///     The handling runs in a transaction, saved and committed after this method. Use the DbContext you are given;
    ///     you may save many times or use savepoints, but must not begin a transaction of your own. A failure runs the
    ///     handling again from the start: what it did outside the database, such as sending an email, is done again.
    /// </remarks>
    /// <param name="message">The message.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the message is handled.</returns>
    Task HandleAsync(T message, CancellationToken ct);
}
