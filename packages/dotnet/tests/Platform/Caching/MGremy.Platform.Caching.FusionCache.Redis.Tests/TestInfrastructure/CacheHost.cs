using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Caching.FusionCache.Extensions;
using MGremy.Platform.Caching.FusionCache.Redis.Extensions;
using MGremy.Platform.Modules.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Caching.FusionCache.Redis.Tests.TestInfrastructure;

/// <summary>
/// One running instance of an application: two modules, each with its cache, on the Redis of the test. Two of them on
/// the same Redis are two instances of the same application.
/// </summary>
public sealed class CacheHost : IDisposable
{
    private readonly IHost _host;

    /// <summary>The cache of the module <c>alpha</c>.</summary>
    public ICacheService Alpha => _host.Services.GetRequiredKeyedService<ICacheService>(AlphaModule.Id);

    /// <summary>The cache of the module <c>beta</c>.</summary>
    public ICacheService Beta => _host.Services.GetRequiredKeyedService<ICacheService>(BetaModule.Id);

    public IServiceProvider Services => _host.Services;

    public IHost Application => _host;

    private CacheHost(IHost host)
    {
        _host = host;
    }

    public static CacheHost Start(string redisConnectionString)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "true",
            ["Modules:Plain:Enabled"] = "true"
        });

        builder.Services.AddCaching(c => c
            .UseFusionCache()
            .WithRedis(o => o.ConnectionString = redisConnectionString));
        builder.AddModules(m => m
            .Module<AlphaDefinition>(module => module.AddCache())
            .Module<BetaDefinition>(module => module.AddCache())
            .Module<PlainDefinition>(_ => { }));

        return new CacheHost(builder.Build());
    }

    public void Dispose()
    {
        _host.Dispose();
    }
}
