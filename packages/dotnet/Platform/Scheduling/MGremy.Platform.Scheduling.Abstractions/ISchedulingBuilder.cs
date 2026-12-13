using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Scheduling.Abstractions;

/// <summary>
///     Configures the scheduler of a host. A scheduler package adds its own methods to it.
/// </summary>
public interface ISchedulingBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }
}
