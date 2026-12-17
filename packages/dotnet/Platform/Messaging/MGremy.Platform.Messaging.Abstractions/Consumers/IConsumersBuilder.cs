using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Abstractions.Consumers;

/// <summary>
///     Declares what a module consumes: the messages it handles.
/// </summary>
public interface IConsumersBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }

    /// <summary>
    ///     Registers the handler of a message, from a queue of its own: <c>{module}.on.{message}</c>. A module handles a
    ///     message once: a second handler of the same message is a startup problem.
    /// </summary>
    /// <typeparam name="TMessage">The message type.</typeparam>
    /// <typeparam name="THandler">The handler type.</typeparam>
    /// <param name="publisherId">
    ///     The module the message belongs to: the publisher of an event, such as <c>BlogsModule.Id</c>, or the module
    ///     itself for a command it handles.
    /// </param>
    /// <returns>This builder.</returns>
    IConsumersBuilder Handle<TMessage, THandler>(string publisherId)
      where TMessage : class
      where THandler : class, IMessageHandler<TMessage>;
}
