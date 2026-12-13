namespace MGremy.Platform.Scheduling.Abstractions;

/// <summary>
///     A task scheduled by an active module. Every one is registered as a singleton, for the scheduler of the host to
///     read.
/// </summary>
/// <param name="ModuleId">The identifier of the module scheduling the task.</param>
/// <param name="Name">The name of the task, such as <c>blogs.purge-drafts</c>, unique in the host.</param>
/// <param name="Cron">The 5-field cron expression, the one of the configuration when it has one.</param>
/// <param name="RunAsync">
///     Runs the task in the given scope. It is built where the type of the task is known, so the scheduler runs it without
///     knowing that type.
/// </param>
public sealed record ScheduleRegistration(
    string ModuleId,
    string Name,
    string Cron,
    Func<IServiceProvider, CancellationToken, Task> RunAsync);
