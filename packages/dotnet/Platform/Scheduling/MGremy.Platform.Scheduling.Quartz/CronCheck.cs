using MGremy.Platform.Abstractions.Startup;
using MGremy.Platform.Scheduling.Abstractions;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     Refuses to start when the cron of a task is not valid: only the scheduler knows the syntax it reads.
/// </summary>
internal sealed class CronCheck : IStartupCheck
{
    private readonly IEnumerable<ScheduleRegistration> _registrations;

    public CronCheck(IEnumerable<ScheduleRegistration> registrations)
    {
        _registrations = registrations;
    }

    public Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct)
    {
        IReadOnlyList<string> problems =
        [
            .. _registrations
                .Where(x => !CronExpression.TryParse(x.Cron, CronFormat.Unix, out _))
                .Select(x => $"The task '{x.Name}' has an invalid cron expression '{x.Cron}': " +
                             "it must be a 5-field Unix cron: minute hour day-of-month month day-of-week.")
        ];

        return Task.FromResult(problems);
    }
}
