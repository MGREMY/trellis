using MGremy.Platform.Caching.Abstractions;
using Microsoft.Extensions.Caching.Distributed;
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
    private readonly IDistributedCache? _distributedCache;
    private readonly IFusionCacheBackplane? _backplane;
    private readonly ILoggerFactory? _loggers;

    public FusionCacheEngine(
        IOptions<FusionCacheOption> option,
        IFusionCacheSerializer serializer,
        IDistributedCache? distributedCache = null,
        IFusionCacheBackplane? backplane = null,
        ILoggerFactory? loggers = null)
    {
        _option = option.Value;
        _serializer = serializer;
        _distributedCache = distributedCache;
        _backplane = backplane;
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

        if (_backplane is not null)
            cache.SetupBackplane(_backplane);

        return new FusionCacheService(cache);
    }
}
