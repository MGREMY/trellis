using MGremy.Platform.Caching.Abstractions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Backplane;
using ZiggyCreatures.Caching.Fusion.Serialization;
using ZiggyFusionCache = ZiggyCreatures.Caching.Fusion.FusionCache;

namespace MGremy.Platform.Caching.FusionCache;

/// <summary>
///     Creates the FusionCache of a module, with the distributed cache and the backplane of the host when it has some.
/// </summary>
/// <remarks>
///     The caches are built here rather than declared with <c>AddFusionCache(name)</c>: a module declares its cache
///     without knowing the engine, and before or after <c>UseFusionCache</c>.
/// </remarks>
internal sealed class FusionCacheEngine : ICacheEngine
{
    private readonly FusionCacheOption _option;
    private readonly IFusionCacheSerializer _serializer;
    private readonly IServiceProvider _services;
    private readonly IDistributedCache? _distributedCache;
    private readonly ILoggerFactory? _loggers;

    public FusionCacheEngine(
        IOptions<FusionCacheOption> option,
        IFusionCacheSerializer serializer,
        IServiceProvider services,
        IDistributedCache? distributedCache = null,
        ILoggerFactory? loggers = null)
    {
        _option = option.Value;
        _serializer = serializer;
        _services = services;
        _distributedCache = distributedCache;
        _loggers = loggers;
    }

    public ICacheService Create(string moduleId)
    {
        var cache = new ZiggyFusionCache(
            Options.Create(new FusionCacheOptions
            {
                CacheName = moduleId,
                // The distributed cache is shared by every module: the prefix keeps their keys apart
                CacheKeyPrefix = $"{moduleId}:",
                DefaultEntryOptions = new FusionCacheEntryOptions { Duration = _option.Duration },
            }),
            logger: _loggers?.CreateLogger<ZiggyFusionCache>());

        // Registered by ASP.NET Core for its sessions: it lives in this instance only, so it is not a distributed cache
        if (_distributedCache is not null and not MemoryDistributedCache)
            cache.SetupDistributedCache(_distributedCache, _serializer);

        // One backplane per cache: a backplane subscribes for a single cache, so a shared one would only notify the last
        // module, and a clear or a removal in another module would never reach the other instances
        if (_services.GetService<IFusionCacheBackplane>() is { } backplane)
            cache.SetupBackplane(backplane);

        return new FusionCacheService(cache);
    }
}
