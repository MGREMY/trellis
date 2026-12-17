using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Scheduling.Abstractions.Extensions;

/// <summary>
///     Declares the scheduler of a host and the scheduled tasks of its modules.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Runs the tasks the active modules schedule. Only the host that should run them calls it, such as the
        ///     Worker: an API declares the same modules and their tasks, but does not run them.
        /// </summary>
        /// <param name="configure">Chooses the scheduler, such as <c>UseQuartz</c>.</param>
        /// <returns>The service collection.</returns>
        /// <example>
        ///     <code>
        /// services.AddScheduling(s => s.UseQuartz(o => o.Store = new PostgresQuartzStore()));
        ///     </code>
        /// </example>
        public IServiceCollection AddScheduling(Action<ISchedulingBuilder> configure)
        {
            configure(new SchedulingBuilder(services));

            return services;
        }
    }

    extension(IModuleBuilder module)
    {
        /// <summary>
        ///     Declares the tasks the module runs on a schedule. They are registered whatever the host: only a host with a
        ///     scheduler (<c>AddScheduling</c>) runs them, once across its instances.
        /// </summary>
        /// <remarks>
        ///     The configuration section of the module can change the cron of a task (<c>Schedules:PurgeDrafts</c>).
        /// </remarks>
        /// <param name="configure">Declares the tasks.</param>
        /// <returns>The module builder.</returns>
        /// <example>
        ///     <code>
        /// // In the registration of the module
        /// posts.AddSchedules(s => s
        ///     .Run&lt;CleanTempFolder>("0 3 * * *")
        ///     .Send&lt;PurgeDrafts>("0 5 * * *"));
        ///     </code>
        /// </example>
        public IModuleBuilder AddSchedules(Action<IScheduleBuilder> configure)
        {
            configure(new ScheduleBuilder(module));

            return module;
        }
    }
}
