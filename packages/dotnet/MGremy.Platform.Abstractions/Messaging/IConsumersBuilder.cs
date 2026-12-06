using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Abstractions.Messaging;

/// <summary>
///     Declares what a module consumes: the messages it handles and the commands it schedules.
/// </summary>
public interface IConsumersBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }

    /// <summary>Registers the handler of a message.</summary>
    /// <typeparam name="TMessage">The message type.</typeparam>
    /// <typeparam name="THandler">The handler type.</typeparam>
    /// <returns>This builder.</returns>
    IConsumersBuilder Handle<TMessage, THandler>()
        where TMessage : class
        where THandler : class, IMessageHandler<TMessage>;

    /// <summary>Sends a command on a schedule.</summary>
    /// <typeparam name="TCommand">The command type, created with its default values.</typeparam>
    /// <param name="cron">The cron expression of the schedule, which the configuration of the module can override.</param>
    /// <returns>This builder.</returns>
    IConsumersBuilder Schedule<TCommand>(string cron)
        where TCommand : class, new();
}
