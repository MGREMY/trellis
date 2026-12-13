using MGremy.Platform.Realtime.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Realtime.Redis.Extensions;

/// <summary>
///     Carries the realtime signals through Redis.
/// </summary>
public static class Extensions
{
    extension(IRealtimeBuilder realtime)
    {
        /// <summary>
        ///     Carries the signals through Redis publish/subscribe, with a connection of its own opened when the first
        ///     signal is published or listened to. A callback that throws is logged and the subscription goes on.
        /// </summary>
        /// <param name="configure">Gives the connection string of Redis.</param>
        /// <returns>The realtime builder.</returns>
        /// <example>
        ///     <code>
        /// services.AddRealtime(r => r.UseRedis(o => o.ConnectionString = configuration.GetConnectionString("redis")!));
        ///     </code>
        /// </example>
        public IRealtimeBuilder UseRedis(Action<RedisRealtimeOption> configure)
        {
            realtime.Services.AddOptions<RedisRealtimeOption>()
                .Configure(configure)
                .Validate(
                    o => !string.IsNullOrWhiteSpace(o.ConnectionString),
                    "RedisRealtimeOption.ConnectionString must be set, such as localhost:6379.")
                .ValidateOnStart();

            realtime.Services.AddSingleton<IRealtimeSignal, RedisRealtimeSignal>();

            return realtime;
        }
    }
}
