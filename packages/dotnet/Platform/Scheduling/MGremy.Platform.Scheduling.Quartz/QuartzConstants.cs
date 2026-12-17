namespace MGremy.Platform.Scheduling.Quartz;

internal static class QuartzConstants
{
    /// <summary>The default name of the scheduler, the one Quartz uses.</summary>
    public const string SchedulerName = "QuartzScheduler";

    /// <summary>The default group of the jobs and triggers of the package.</summary>
    public const string Group = "scheduled-commands";

    /// <summary>The default prefix of the Quartz tables.</summary>
    public const string TablePrefix = "quartz_";

    /// <summary>The key of the job data holding the name of the job, to find its registration.</summary>
    public const string JobNameKey = "job";
}
