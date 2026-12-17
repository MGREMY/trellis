using MGremy.Platform.Realtime.Abstractions.Extensions;
using MGremy.Platform.Realtime.Redis;
using MGremy.Platform.Realtime.Redis.Extensions;
using Microsoft.Extensions.Options;

namespace MyApp.Host.Worker.Extension.Configuration;

public static class RealtimeConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the signals between the instances, through the Redis of the cache: the Worker sends them to every API.
        /// </summary>
        public TBuilder AddAppRealtime()
        {
            builder.Services
                .AddOptions<RedisRealtimeOption>()
                .Configure<IOptions<WorkerOption>>((options, workerOptions) =>
                {
                    options.ConnectionString = workerOptions.Value.Cache.ConnectionString;
                });

            // The connection string is set above, from the configuration of the Worker
            builder.Services.AddRealtime(realtime => realtime.UseRedis(_ => { }));

            return builder;
        }
    }
}
