using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Caching.FusionCache.Extensions;
using MGremy.Platform.Modules.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Caching.FusionCache.Tests.TestInfrastructure;

/// <summary>One instance of an application, its caches in memory only: the modules alpha and beta, each with its cache.</summary>
public sealed class CacheHost : IDisposable
{
    private readonly IHost _host;

    /// <summary>The cache of the module <c>alpha</c>.</summary>
    public ICacheService Alpha => _host.Services.GetRequiredKeyedService<ICacheService>(AlphaDefinition.ModuleId);

    /// <summary>The cache of the module <c>beta</c>.</summary>
    public ICacheService Beta => _host.Services.GetRequiredKeyedService<ICacheService>(BetaDefinition.ModuleId);

    public IHost Application => _host;

    private CacheHost(IHost host)
    {
        _host = host;
    }

    public static CacheHost Start(Action<FusionCacheOption>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "true"
        });

        builder.Services.AddCaching(c => c.UseFusionCache(configure));
        builder.AddModules(m => m
            .Module<AlphaDefinition>(module => module.AddCache())
            .Module<BetaDefinition>(module => module.AddCache()));

        return new CacheHost(builder.Build());
    }

    public void Dispose()
    {
        _host.Dispose();
    }
}
