using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Caching.FusionCache.Extensions;
using MGremy.Platform.Caching.FusionCache.Redis;
using MGremy.Platform.Caching.FusionCache.Redis.Extensions;
using Microsoft.Extensions.Options;

namespace MyApp.Host.Worker.Extension.Configuration;

public static class CachingConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the cache of the modules: in memory, shared between the instances through Redis.
        /// </summary>
        public TBuilder AddAppCaching()
        {
            builder.Services
                .AddOptions<RedisOption>()
                .Configure<IOptions<WorkerOption>>((options, workerOptions) =>
                {
                    options.ConnectionString = workerOptions.Value.Cache.ConnectionString;
                });

            // The connection string is set above, from the configuration of the Worker
            builder.Services.AddCaching(caching => caching
                .UseFusionCache()
                .WithRedis(_ => { }));

            return builder;
        }
    }
}
