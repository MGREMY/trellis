using MGremy.Platform.Caching.Abstractions;
using ZiggyCreatures.Caching.Fusion;

namespace MGremy.Platform.Caching.FusionCache;

/// <summary>
///     <see cref="ICacheService" /> on the FusionCache of one module, which it owns: the cache is disposed with it.
/// </summary>
internal sealed class FusionCacheService : ICacheService, IDisposable
{
    private readonly IFusionCache _cache;

    public FusionCacheService(IFusionCache cache)
    {
        _cache = cache;
    }

    public async ValueTask<CacheResult<T>> TryGetAsync<T>(string key, CancellationToken ct = default)
    {
        var value = await _cache.TryGetAsync<T>(key, token: ct);

        return value.HasValue
            ? new CacheResult<T>(true, value.Value)
            : CacheResult<T>.Miss;
    }

    public ValueTask<T> GetOrSetAsync<T>(string key,
        Func<CancellationToken, ValueTask<T>> factory,
        IReadOnlyCollection<string>? tags = null,
        CancellationToken ct = default)
    {
        return _cache.GetOrSetAsync<T>(key, async (_, token) => await factory(token), tags: tags, token: ct);
    }

    public ValueTask SetAsync<T>(string key,
        T value,
        IReadOnlyCollection<string>? tags = null,
        CancellationToken ct = default)
    {
        return _cache.SetAsync(key, value, tags: tags, token: ct);
    }

    public ValueTask RemoveAsync(string key, CancellationToken ct = default)
    {
        return _cache.RemoveAsync(key, token: ct);
    }

    public ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default)
    {
        return _cache.RemoveByTagAsync(tag, token: ct);
    }

    public ValueTask Clear(CancellationToken ct = default)
    {
        return _cache.ClearAsync(token: ct);
    }

    public void Dispose()
    {
        _cache.Dispose();
    }
}
