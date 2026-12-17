using MGremy.Platform.Caching.Abstractions;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZiggyCreatures.Caching.Fusion.Backplane;
using ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis;

namespace MGremy.Platform.Caching.FusionCache.Redis.Extensions;

/// <summary>
///     Shares the FusionCache of the modules between the instances through Redis.
/// </summary>
public static class Extensions
{
    extension(ICachingBuilder caching)
    {
        /// <summary>
        ///     Uses Redis as the distributed cache (L2) shared by every instance, and as the backplane that propagates a
        ///     change to the memory cache (L1) of every instance.
        /// </summary>
        /// <param name="configure">Gives the connection string of Redis.</param>
        /// <returns>The caching builder.</returns>
        /// <example>
        ///     <code>
        /// services.AddCaching(c => c
        ///     .UseFusionCache()
        ///     .WithRedis(o => o.ConnectionString = configuration.GetConnectionString("redis")!));
        ///     </code>
        /// </example>
        public ICachingBuilder WithRedis(Action<RedisOption> configure)
        {
            caching.Services.AddOptions<RedisOption>()
                .Configure(configure)
                .Validate(
                    o => !string.IsNullOrWhiteSpace(o.ConnectionString),
                    "RedisOption.ConnectionString must be set, such as localhost:6379.")
                .ValidateOnStart();

            // Both read the connection string from RedisOption when they are built, so it comes from one place
            caching.Services.AddStackExchangeRedisCache(_ => { });
            caching.Services.AddOptions<RedisCacheOptions>()
                .Configure<IOptions<RedisOption>>((o, redis) => o.Configuration = redis.Value.ConnectionString);

            // Transient: the engine gives its own backplane to the cache of each module
            caching.Services.AddTransient<IFusionCacheBackplane>(services => new RedisBackplane(
                services.GetRequiredService<IOptions<RedisBackplaneOptions>>(),
                services.GetService<ILogger<RedisBackplane>>()));
            caching.Services.AddOptions<RedisBackplaneOptions>()
                .Configure<IOptions<RedisOption>>((o, redis) => o.Configuration = redis.Value.ConnectionString);

            return caching;
        }
    }
}
