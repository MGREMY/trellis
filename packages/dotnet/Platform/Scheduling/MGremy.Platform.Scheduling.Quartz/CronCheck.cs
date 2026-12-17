using System.Text.RegularExpressions;
using MGremy.Platform.Abstractions.Startup;
using MGremy.Platform.Scheduling.Abstractions;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     Refuses to start when the cron of a task is not valid: only the scheduler knows the syntax it reads.
/// </summary>
internal sealed partial class CronCheck : IStartupCheck
{
    // Minute, hour, day of month, month, day of week (0 and 7 are Sunday)
    private static readonly (int Min, int Max)[] Ranges = [(0, 59), (0, 23), (1, 31), (1, 12), (0, 7)];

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
                .Where(x => !IsValid(x.Cron))
                .Select(x => $"The task '{x.Name}' has an invalid cron expression '{x.Cron}': " +
                             "it must be a 5-field Unix cron: minute hour day-of-month month day-of-week.")
        ];

        return Task.FromResult(problems);
    }

    // Quartz parses a value out of its range, such as minute 99, and silently schedules another time
    private static bool IsValid(string cron)
    {
        return CronExpression.TryParse(cron, CronFormat.Unix, out _)
               && cron.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                   .Zip(Ranges)
                   .All(x => NumberRegex().Matches(x.First)
                       .Select(number => int.Parse(number.Value))
                       .All(number => number >= x.Second.Min && number <= x.Second.Max));
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberRegex();
}
