using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Caching.Abstractions;

/// <summary>
///     Configures the cache of a host: its engine, and what the engine relies on. An engine package adds its own
///     methods to it.
/// </summary>
public interface ICachingBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }
}
