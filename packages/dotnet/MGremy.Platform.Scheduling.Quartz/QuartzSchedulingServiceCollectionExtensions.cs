using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     Registers the scheduled commands on Quartz.NET.
/// </summary>
public static class QuartzSchedulingServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Runs the schedules that the active modules declared: at each due time, one Worker among those sharing the
        ///     database sends the command as the system, then saves <typeparamref name="TDbContext" />, which sends it. A run
        ///     missed while every Worker was down is caught up once. At startup, the schedules of the database are brought in
        ///     line with the registered ones.
        /// </summary>
        /// <remarks>
        ///     The Quartz tables must exist in the <c>quartz</c> schema: the application's migration runs the
        ///     <c>quartz-postgresql.sql</c> script shipped with the package. Startup fails with a
        ///     <see cref="PlatformStartupException" /> when a cron expression is not valid or the tables are missing.
        ///     The cron expressions have 5 fields and are read in UTC.
        /// </remarks>
        /// <typeparam name="TDbContext">The DbContext whose save sends the commands, the outbox of the application.</typeparam>
        /// <param name="connectionString">The connection string of the PostgreSQL database holding the Quartz tables.</param>
        /// <returns>The service collection.</returns>
        public IServiceCollection AddQuartzScheduling<TDbContext>(string connectionString)
            where TDbContext : DbContext
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddQuartz(quartz =>
            {
                quartz.ConfigureScheduler(options =>
                {
                    options.InstanceName = SchedulerSetup.Name;
                    options.GenerateInstanceId = true;
                });
                quartz.UsePersistentStore(store =>
                {
                    store.UsePostgres(connectionString);
                    store.UseClustering();
                    store.UseSystemTextJsonSerializer();
                    store.ConfigureStore(options =>
                    {
                        options.TablePrefix = SchedulerSetup.TablePrefix;
                        options.StoreJobDataAsStrings = true;
                    });
                });
            });
            services.TryAddTransient<ScheduledCommandJob>();
            services.TryAddScoped<IUnitOfWork, UnitOfWork<TDbContext>>();
            services.AddSingleton(new SchedulerConnection(connectionString));
            services.AddHostedService<SchedulerHostedService>();

            return services;
        }
    }
}
