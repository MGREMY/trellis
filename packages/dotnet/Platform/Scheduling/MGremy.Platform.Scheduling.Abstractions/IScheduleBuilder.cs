using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Scheduling.Abstractions;

/// <summary>
///     Declares the tasks a module runs on a schedule. A package adds its own kinds of task to it, such as
///     <c>Send&lt;TCommand&gt;</c> of the messaging.
/// </summary>
public interface IScheduleBuilder
{
    /// <summary>Gets the module declaring the tasks.</summary>
    IModuleBuilder Module { get; }

    /// <summary>Runs a task on a schedule.</summary>
    /// <typeparam name="TTask">The task, registered as a scoped service.</typeparam>
    /// <param name="cron">The 5-field cron expression, in UTC, which the configuration of the module can override.</param>
    /// <returns>This builder.</returns>
    IScheduleBuilder Run<TTask>(string cron)
        where TTask : class, IScheduledTask;

    /// <summary>
    ///     Runs code on a schedule. The other methods of this builder rely on it; a package adding a kind of task uses it
    ///     too.
    /// </summary>
    /// <typeparam name="T">The type naming the task: <c>PurgeDrafts</c> gives <c>{module}.purge-drafts</c>, and the
    /// setting <c>Schedules:PurgeDrafts</c> of the module overrides <paramref name="cron" />.</typeparam>
    /// <param name="cron">The 5-field cron expression, in UTC.</param>
    /// <param name="run">Runs the task in the scope of the run.</param>
    /// <returns>This builder.</returns>
    IScheduleBuilder Schedule<T>(string cron, Func<IServiceProvider, CancellationToken, Task> run);
}
