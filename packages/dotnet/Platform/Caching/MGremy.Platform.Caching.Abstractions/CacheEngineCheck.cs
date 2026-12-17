using MGremy.Platform.Abstractions.Startup;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Caching.Abstractions;

/// <summary>A module that declared its cache with <c>AddCache</c>.</summary>
internal sealed record CachedModule(string Id);

/// <summary>
///     Refuses to start when a module has a cache but the host has no cache engine. The modules register before or after
///     <c>AddCaching</c>, so only the finished registrations can tell.
/// </summary>
internal sealed class CacheEngineCheck : IStartupCheck
{
    private readonly IServiceProviderIsService _services;
    private readonly IEnumerable<CachedModule> _modules;

    public CacheEngineCheck(IServiceProviderIsService services, IEnumerable<CachedModule> modules)
    {
        _services = services;
        _modules = modules;
    }

    public Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct)
    {
        if (_services.IsService(typeof(ICacheEngine))) return Task.FromResult<IReadOnlyList<string>>([]);

        var modules = string.Join(", ", _modules.Select(x => $"'{x.Id}'").Distinct());

        return Task.FromResult<IReadOnlyList<string>>([
            $"The modules {modules} have a cache, but the host has no cache engine: call AddCaching, for instance with UseFusionCache."
        ]);
    }
}
