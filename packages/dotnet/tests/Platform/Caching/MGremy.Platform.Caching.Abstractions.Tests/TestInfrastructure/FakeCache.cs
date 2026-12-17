using MGremy.Platform.Caching.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Caching.Abstractions.Tests.TestInfrastructure;

/// <summary>A cache that keeps nothing: the tests only check which module it was created for.</summary>
public sealed record FakeCache(string ModuleId) : ICacheService
{
    public ValueTask<CacheResult<T>> TryGetAsync<T>(string key, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public ValueTask<T> GetOrSetAsync<T>(string key,
        Func<CancellationToken, ValueTask<T>> factory,
        IReadOnlyCollection<string>? tags = null,
        CancellationToken ct = default) =>
        throw new NotSupportedException();

    public ValueTask SetAsync<T>(string key, T value, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public ValueTask RemoveAsync(string key, CancellationToken ct = default) => throw new NotSupportedException();

    public ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default) => throw new NotSupportedException();

    public ValueTask Clear(CancellationToken ct = default) => throw new NotSupportedException();
}

public static class FakeCacheEngine
{
    extension(ICachingBuilder caching)
    {
        public ICachingBuilder UseFake()
        {
            caching.Services.AddSingleton<ICacheEngine, Engine>();

            return caching;
        }
    }

    private sealed class Engine : ICacheEngine
    {
        public ICacheService Create(string moduleId) => new FakeCache(moduleId);
    }
}
