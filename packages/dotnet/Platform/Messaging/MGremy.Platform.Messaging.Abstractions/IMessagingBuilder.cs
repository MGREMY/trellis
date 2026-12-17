using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Abstractions;

/// <summary>
///     Configures the messaging of a host: the storage of its messages, its transport, and whether it receives them.
///     A storage or a transport package adds its own methods to it.
/// </summary>
public interface IMessagingBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }
}
