using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Realtime.Abstractions;

/// <summary>
///     Configures the realtime signals of a host: the engine that carries them. An engine package adds its own methods
///     to it.
/// </summary>
public interface IRealtimeBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }
}
