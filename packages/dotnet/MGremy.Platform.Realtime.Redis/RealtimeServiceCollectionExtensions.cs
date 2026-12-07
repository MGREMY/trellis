using MGremy.Platform.Abstractions.Realtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace MGremy.Platform.Realtime.Redis;

/// <summary>
///     Registers the realtime signals on Redis.
/// </summary>
public static class RealtimeServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers <see cref="IRealtimeSignal" /> on Redis publish/subscribe, with a connection of its own opened when
        ///     the first signal is published or listened to. A callback that throws is logged and the subscription goes on.
        /// </summary>
        /// <param name="redisConnectionString">The connection string of Redis, such as <c>localhost:6379</c>.</param>
        /// <returns>The service collection.</returns>
        public IServiceCollection AddRedisRealtimeSignal(string redisConnectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(redisConnectionString);

            services.TryAddSingleton(sp => new RedisRealtimeSignal(
                redisConnectionString,
                sp.GetRequiredService<ILogger<RedisRealtimeSignal>>()));
            services.TryAddSingleton<IRealtimeSignal>(sp => sp.GetRequiredService<RedisRealtimeSignal>());

            return services;
        }
    }
}
