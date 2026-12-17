using MGremy.Platform.Abstractions.Startup.Extensions;
using MGremy.Platform.Scheduling.Abstractions;
using MGremy.Platform.Scheduling.Quartz.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz.Extensions;

/// <summary>
///     Runs the scheduled tasks on Quartz.NET.
/// </summary>
public static class Extensions
{
    extension(ISchedulingBuilder scheduling)
    {
        /// <summary>
        ///     Runs the tasks the active modules schedule, as the system. With a <see cref="QuartzSchedulingOption.Store" />,
        ///     one Worker among those sharing the database runs each due time, and a run missed while every Worker was down
        ///     is caught up once; at startup, the schedules of the database are brought in line with the registered ones.
        ///     Without one, the schedules are kept in memory, for a single Worker.
        /// </summary>
        /// <remarks>
        ///     The cron expressions have 5 fields (minute, hour, day of month, month, day of week from 0 to 7, both meaning
        ///     Sunday) and are read in UTC. Startup fails when one of them is not valid, an out-of-range value included.
        /// </remarks>
        /// <param name="configure">Chooses the store, and changes the names the package gives to what it creates in Quartz.</param>
        /// <returns>The scheduling builder.</returns>
        /// <exception cref="ArgumentException">A name of <see cref="QuartzSchedulingOption" /> is empty.</exception>
        /// <exception cref="InvalidOperationException">Quartz is already the scheduler of the host.</exception>
        /// <example>
        ///     <code>
        /// builder.Services.AddNpgsqlDataSource(connectionString);
        /// builder.Services.AddScheduling(s => s.UseQuartz(o => o.Store = new PostgresQuartzStore()));
        ///     </code>
        /// </example>
        public ISchedulingBuilder UseQuartz(Action<QuartzSchedulingOption>? configure = null)
        {
            var services = scheduling.Services;
            if (services.Any(x => x.ServiceType == typeof(SchedulerHostedService)))
                throw new InvalidOperationException("UseQuartz must be called once.");

            // Applied now and not through IOptions: Quartz reads its settings while the services are registered
            var option = new QuartzSchedulingOption();
            configure?.Invoke(option);

            ArgumentException.ThrowIfNullOrWhiteSpace(option.SchedulerName, nameof(option.SchedulerName));
            ArgumentException.ThrowIfNullOrWhiteSpace(option.Group, nameof(option.Group));
            ArgumentException.ThrowIfNullOrWhiteSpace(option.TablePrefix, nameof(option.TablePrefix));

            services.AddSingleton(Options.Create(option));
            services.AddQuartz(quartz =>
            {
                quartz.ConfigureScheduler(options =>
                {
                    options.InstanceName = option.SchedulerName;
                    // Clustering needs a distinct id for each Worker
                    options.GenerateInstanceId = true;
                    // The stop waits for the running tasks: their token tells them to end
                    options.ShutdownJobInterruption = ShutdownJobInterruption.WhenWaitingForJobs;
                });

                // Without a store, Quartz keeps the schedules in memory
                if (option.Store is { } store)
                    quartz.UsePersistentStore(persistentStore => store.Configure(persistentStore, option));
            });
            services.AddTransient<ScheduledTaskJob>();
            services.AddStartupCheck<CronCheck>();

            // Also registered under its own type, so that a second UseQuartz is seen
            services.AddSingleton<SchedulerHostedService>();
            services.AddHostedService(sp => sp.GetRequiredService<SchedulerHostedService>());

            return scheduling;
        }
    }
}
