using System.Text.Json;
using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Modules;
using Microsoft.Extensions.DependencyInjection;
using ZiggyCreatures.Caching.Fusion;

namespace MGremy.Platform.Caching;

/// <summary>
///     Registers the application cache: the Redis of the host, then one cache for each module.
/// </summary>
public static class CachingServiceCollectionExtensions
{
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromMinutes(5);

    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers what every module cache shares: the Redis used as the distributed cache (L2), the Redis backplane
        ///     that propagates removals to the memory cache (L1) of every instance, and the JSON serializer of the entries.
        ///     The host calls it once, whatever the order of the other registrations.
        /// </summary>
        /// <param name="redisConnectionString">The connection string of Redis, such as <c>localhost:6379</c>.</param>
        /// <returns>The service collection.</returns>
        public IServiceCollection AddRedisCaching(string redisConnectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(redisConnectionString);

            return services
                .AddStackExchangeRedisCache(options => options.Configuration = redisConnectionString)
                .AddFusionCacheStackExchangeRedisBackplane(options => options.Configuration = redisConnectionString)
                // The elements of a tuple are fields: without them, it would come back empty from Redis
                .AddFusionCacheSystemTextJsonSerializer(new JsonSerializerOptions { IncludeFields = true });
        }

        /// <summary>
        ///     Gives the module being registered a cache of its own. Its entries live five minutes unless the code says
        ///     otherwise, and its keys and tags are prefixed with the identifier of the module, in memory and in Redis, so two
        ///     modules using the same key or tag never read, replace or remove each other's entries. The module injects it
        ///     with <c>[FromKeyedServices(MyModule.Id)] ICacheService</c>.
        /// </summary>
        /// <remarks>
        ///     Call it from the services of a module, inside <c>AddModules</c>: a module that does not call it has no cache,
        ///     and the cache of a module is never reachable with the identifier of another one by mistake of the module itself.
        ///     <see cref="AddRedisCaching" /> must also be called by the host.
        /// </remarks>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">No module is being registered.</exception>
        public IServiceCollection AddModuleCache()
        {
            var moduleId = ModuleRegistration.GetCurrentModuleId(services);

            services
                .AddFusionCache(moduleId)
                .WithCacheKeyPrefixByCacheName()
                .WithDefaultEntryOptions(options => options.Duration = DefaultDuration)
                .WithRegisteredSerializer()
                .WithRegisteredDistributedCache()
                .WithRegisteredBackplane();

            return services.AddKeyedSingleton<ICacheService>(
                moduleId,
                (sp, key) => new FusionCacheService(sp.GetRequiredService<IFusionCacheProvider>().GetCache((string)key)));
        }
    }
}
