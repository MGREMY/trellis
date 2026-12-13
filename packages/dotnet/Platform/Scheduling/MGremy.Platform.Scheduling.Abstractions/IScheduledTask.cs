namespace MGremy.Platform.Scheduling.Abstractions;

/// <summary>
///     Code a module runs on a schedule, declared with <c>AddSchedules(s => s.Run&lt;TTask&gt;(cron))</c>.
/// </summary>
/// <remarks>
///     The task is resolved in a new scope at each run, so it injects what it needs. It runs as the system: the
///     <c>ICurrentActor</c> of the scope is a <c>SystemActor</c> named after the task.
/// </remarks>
public interface IScheduledTask
{
    /// <summary>Runs the task.</summary>
    /// <param name="ct">The cancellation token, cancelled when the host stops.</param>
    Task RunAsync(CancellationToken ct);
}
