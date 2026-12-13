using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Abstractions.Consumers;

/// <summary>
///     Declares what a module consumes: the messages it handles.
/// </summary>
public interface IConsumersBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }

    /// <summary>Registers the handler of a message.</summary>
    /// <typeparam name="TMessage">The message type.</typeparam>
    /// <typeparam name="THandler">The handler type.</typeparam>
    /// <param name="publisherId">The identifier of the module publishing the message, such as <c>BlogsModule.Id</c>.</param>
    /// <returns>This builder.</returns>
    IConsumersBuilder Handle<TMessage, THandler>(string publisherId)
      where TMessage : class
      where THandler : class, IMessageHandler<TMessage>;
}
