using System.Data.Common;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Quartz.Extensions;
using MGremy.Platform.Scheduling.Quartz.Stores;
using Npgsql;

namespace MyApp.Host.Worker.Extension.Configuration;

public static class SchedulingConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the scheduler of the modules. The schedules are in PostgreSQL: one Worker runs each due time, and
        ///     a missed one is caught up. Quartz creates its tables when the Worker starts.
        /// </summary>
        public TBuilder AddAppScheduling()
        {
            // Where Quartz takes its connections. AppDbContext has its own
            builder.Services.AddSingleton<DbDataSource>(sp =>
                NpgsqlDataSource.Create(sp.GetAppOption().Database.ConnectionString));

            builder.Services.AddScheduling(scheduling => scheduling
                .UseQuartz(options => options.Store = new PostgresQuartzStore()));

            return builder;
        }
    }
}
