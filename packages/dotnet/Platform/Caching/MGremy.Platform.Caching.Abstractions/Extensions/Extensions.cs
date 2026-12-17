using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Startup.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Caching.Abstractions.Extensions;

/// <summary>
///     Declares the cache of a host and the cache of its modules.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the cache engine of the host. The modules declare their own cache with <c>AddCache</c>, before or
        ///     after this call.
        /// </summary>
        /// <param name="configure">Chooses the engine, such as <c>UseFusionCache</c>.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">The cache is already added, or <paramref name="configure"/> chooses no engine.</exception>
        /// <example>
        ///     <code>
        /// services.AddCaching(c => c
        ///     .UseFusionCache()
        ///     .WithRedis(o => o.ConnectionString = configuration.GetConnectionString("redis")!));
        ///     </code>
        /// </example>
        public IServiceCollection AddCaching(Action<ICachingBuilder> configure)
        {
            if (services.Any(x => x.ServiceType == typeof(ICacheEngine)))
                throw new InvalidOperationException("AddCaching must be called once, with the engine of the host.");

            configure(new CachingBuilder(services));

            if (services.All(x => x.ServiceType != typeof(ICacheEngine)))
                throw new InvalidOperationException("AddCaching needs a cache engine, for instance UseFusionCache.");

            return services;
        }
    }

    extension(IModuleBuilder module)
    {
        /// <summary>
        ///     Gives the module its own cache: an <see cref="ICacheService" /> keyed by the id of the module, whose keys
        ///     and tags cannot collide with the ones of another module. The host refuses to start when it has no cache
        ///     engine (<c>AddCaching</c>).
        /// </summary>
        /// <returns>The module builder.</returns>
        /// <example>
        ///     <code>
        /// // In the registration of the module
        /// roles.AddCache();
        ///
        /// public RolesService([FromKeyedServices(RolesModule.Id)] ICacheService cache)
        ///     </code>
        /// </example>
        public IModuleBuilder AddCache()
        {
            module.Services.TryAddKeyedSingleton<ICacheService>(
                module.ModuleId,
                (sp, key) => sp.GetRequiredService<ICacheEngine>().Create((string)key));
            module.Services.AddSingleton(new CachedModule(module.ModuleId));
            module.Services.AddStartupCheck<CacheEngineCheck>();

            return module;
        }
    }
}
