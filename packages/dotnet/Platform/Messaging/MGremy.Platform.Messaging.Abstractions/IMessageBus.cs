namespace MGremy.Platform.Messaging.Abstractions;

/// <summary>
///     Sends messages to other modules. A message is saved in an outbox, then a Worker sends it: the methods ending in
///     <c>OnSave</c> save it with the other changes of the caller, the others save it at once.
/// </summary>
public interface IMessageBus
{
    /// <summary>
    ///     Publishes an event with the changes of the caller: it is saved by the next <c>SaveChangesAsync</c> of the
    ///     caller, and never if that save fails. For an event announcing these changes.
    /// </summary>
    /// <typeparam name="T">The event type.</typeparam>
    /// <param name="moduleId">The identifier of the module publishing the event, such as <c>BlogsModule.Id</c>.</param>
    /// <param name="message">The event.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the message is in the outbox, or added to the changes of the caller.</returns>
    Task PublishOnSaveAsync<T>(string moduleId, T message, CancellationToken ct = default)
      where T : class;

    /// <summary>
    ///     Sends a command with the changes of the caller: it is saved by the next <c>SaveChangesAsync</c> of the
    ///     caller, and never if that save fails.
    /// </summary>
    /// <typeparam name="T">The command type.</typeparam>
    /// <param name="moduleId">The identifier of the module handling the command, such as <c>PostsModule.Id</c>.</param>
    /// <param name="command">The command.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the message is in the outbox, or added to the changes of the caller.</returns>
    /// <exception cref="InvalidOperationException">The module that handles the command is not active.</exception>
    Task SendOnSaveAsync<T>(string moduleId, T command, CancellationToken ct = default)
      where T : class;

    /// <summary>
    ///     Publishes an event now, apart from the changes the caller has not saved: for a caller with nothing to save.
    /// </summary>
    /// <typeparam name="T">The event type.</typeparam>
    /// <param name="moduleId">The identifier of the module publishing the event, such as <c>BlogsModule.Id</c>.</param>
    /// <param name="message">The event.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the message is in the outbox, or added to the changes of the caller.</returns>
    Task PublishAsync<T>(string moduleId, T message, CancellationToken ct = default)
      where T : class;

    /// <summary>
    ///     Sends a command now, apart from the changes the caller has not saved: for a caller with nothing to save, such
    ///     as a schedule.
    /// </summary>
    /// <typeparam name="T">The command type.</typeparam>
    /// <param name="moduleId">The identifier of the module handling the command, such as <c>PostsModule.Id</c>.</param>
    /// <param name="command">The command.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the message is in the outbox, or added to the changes of the caller.</returns>
    /// <exception cref="InvalidOperationException">The module that handles the command is not active.</exception>
    Task SendAsync<T>(string moduleId, T command, CancellationToken ct = default)
      where T : class;
}
