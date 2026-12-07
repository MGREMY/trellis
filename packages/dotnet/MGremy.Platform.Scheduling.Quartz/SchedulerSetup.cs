namespace MGremy.Platform.Scheduling.Quartz;

internal static class SchedulerSetup
{
    public const string Name = "mgremy-platform";

    /// <summary>The group of every job and trigger of the package: the ones it owns, and may delete.</summary>
    public const string Group = "mgremy-platform";

    public const string Schema = "quartz";

    public const string TablePrefix = "quartz.qrtz_";
}

internal sealed record SchedulerConnection(string ConnectionString);
