using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions.Consumers;
using MGremy.Platform.Scheduling.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Abstractions.Extensions;

/// <summary>
///     Declares what a module consumes.
/// </summary>
public static class Extensions
{
    extension(IModuleBuilder module)
    {
        /// <summary>
        ///     Declares the messages the module handles. They are registered whatever the host: only a host receiving
        ///     messages (<c>AddConsumers</c> of the messaging) reads them.
        /// </summary>
        /// <remarks>
        ///     The configuration section of the module can change the parallelism of a handler
        ///     (<c>Consumers:BlogArchived:Parallelism</c>, 1 by default).
        /// </remarks>
        /// <param name="configure">Declares the handlers.</param>
        /// <returns>The module builder.</returns>
        /// <example>
        ///     <code>
        /// builder.AddModules(m => m
        ///     .Module&lt;PostsModuleDefinition>(p => p
        ///         .AddConsumers(c => c
        ///             .Handle&lt;BlogArchived, BlogArchivedHandler>(BlogsModule.Id)));
        ///     </code>
        /// </example>
        public IModuleBuilder AddConsumers(Action<IConsumersBuilder> configure)
        {
            configure(new ConsumersBuilder(module));

            return module;
        }
    }

    extension(IScheduleBuilder schedules)
    {
        /// <summary>
        ///     Sends a command to the module on a schedule, as the system. The handler of the command does the work, with
        ///     what the messaging gives it: one handling across the Workers, retries and the error queue.
        /// </summary>
        /// <typeparam name="TCommand">The command, created with its default values.</typeparam>
        /// <param name="cron">The 5-field cron expression, in UTC, which the configuration of the module can override
        /// (<c>Schedules:PurgeDrafts</c>).</param>
        /// <returns>The schedule builder.</returns>
        /// <example>
        ///     <code>
        /// .Module&lt;PostsModuleDefinition>(posts => posts
        ///     .AddConsumers(c => c.Handle&lt;PurgeDrafts, PurgeDraftsHandler>(PostsModule.Id))
        ///     .AddSchedules(s => s.Send&lt;PurgeDrafts>("0 5 * * *")))
        ///     </code>
        /// </example>
        public IScheduleBuilder Send<TCommand>(string cron)
            where TCommand : class, new()
        {
            // Copied so the function keeps the id only, not the builder and the module it holds
            var moduleId = schedules.Module.ModuleId;

            return schedules.Schedule<TCommand>(
                cron,
                (services, ct) => services.GetRequiredService<IMessageBus>().SendAsync(moduleId, new TCommand(), ct));
        }
    }
}
