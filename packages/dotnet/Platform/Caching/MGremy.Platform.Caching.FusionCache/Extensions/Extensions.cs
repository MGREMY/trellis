using System.Text.Json;
using MGremy.Platform.Caching.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ZiggyCreatures.Caching.Fusion.Serialization;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

namespace MGremy.Platform.Caching.FusionCache.Extensions;

/// <summary>
///     Uses FusionCache as the cache engine.
/// </summary>
public static class Extensions
{
    extension(ICachingBuilder caching)
    {
        /// <summary>
        ///     Uses FusionCache: one cache per module, in memory (L1) on each instance. When the host registers an
        ///     <c>IDistributedCache</c> (L2) or a FusionCache backplane, every module cache uses them, whatever the order
        ///     of the registrations: <c>WithRedis</c> registers both, and any other implementation works the same way.
        /// </summary>
        /// <remarks>
        ///     The entries of the distributed cache are serialized in JSON, fields included (the elements of a tuple are
        ///     fields). Register another <c>IFusionCacheSerializer</c> to replace it.
        /// </remarks>
        /// <param name="configure">Changes the settings of the caches.</param>
        /// <returns>The caching builder.</returns>
        public ICachingBuilder UseFusionCache(Action<FusionCacheOption>? configure = null)
        {
            caching.Services.AddOptions<FusionCacheOption>()
                .Configure(o => configure?.Invoke(o))
                .Validate(o => o.Duration > TimeSpan.Zero, "FusionCacheOption.Duration must be positive.")
                .ValidateOnStart();

            caching.Services.TryAddSingleton<IFusionCacheSerializer>(
                new FusionCacheSystemTextJsonSerializer(new JsonSerializerOptions { IncludeFields = true }));
            caching.Services.AddSingleton<ICacheEngine, FusionCacheEngine>();

            return caching;
        }
    }
}
