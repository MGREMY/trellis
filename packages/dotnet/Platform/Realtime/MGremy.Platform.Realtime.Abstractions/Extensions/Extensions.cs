using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Realtime.Abstractions.Extensions;

/// <summary>
///     Declares the realtime signals of a host.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the realtime signals of the host: an <see cref="IRealtimeSignal" /> whose channels are global, shared
        ///     by every module and every instance.
        /// </summary>
        /// <param name="configure">Chooses the engine, such as <c>UseRedis</c>.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">The realtime signals are already added, or <paramref name="configure"/> chooses no engine.</exception>
        /// <example>
        ///     <code>
        /// services.AddRealtime(r => r.UseRedis(o => o.ConnectionString = configuration.GetConnectionString("redis")!));
        ///     </code>
        /// </example>
        public IServiceCollection AddRealtime(Action<IRealtimeBuilder> configure)
        {
            if (services.Any(x => x.ServiceType == typeof(IRealtimeSignal)))
                throw new InvalidOperationException("AddRealtime must be called once, with the engine of the host.");

            configure(new RealtimeBuilder(services));

            if (services.All(x => x.ServiceType != typeof(IRealtimeSignal)))
                throw new InvalidOperationException("AddRealtime needs an engine, for instance UseRedis.");

            return services;
        }
    }
}
