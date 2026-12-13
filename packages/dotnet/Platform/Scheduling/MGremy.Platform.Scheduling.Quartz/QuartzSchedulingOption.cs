using MGremy.Platform.Scheduling.Quartz.Stores;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     Where Quartz keeps the schedules, and the names the package gives to what it creates in Quartz. Choose the names once,
///     before the first deployment: changing one on a database that already holds schedules does not move them.
/// </summary>
public sealed class QuartzSchedulingOption
{
    /// <summary>
    ///     Gets or sets the database of the schedules, such as <see cref="PostgresQuartzStore" />. <c>null</c> by default:
    ///     the schedules are kept in memory, for a single Worker only (with several, each one runs every task), and a run
    ///     missed while the Worker was down is not caught up.
    /// </summary>
    public IQuartzStore? Store { get; set; }

    /// <summary>
    ///     Gets or sets the name of the scheduler, shared by every Worker of the cluster, written in the logs and in every
    ///     row of the tables. Under a new name, the scheduler starts empty and the rows of the old one are left behind,
    ///     with the catch-up of their missed runs.
    /// </summary>
    public string SchedulerName { get; set; } = QuartzConstants.SchedulerName;

    /// <summary>
    ///     Gets or sets the group of every job and trigger of the package: the ones it owns, and deletes when no module
    ///     declares them any more. Under a new group, the jobs of the old one are not deleted and keep sending their
    ///     command, which is then sent twice until they are deleted by hand.
    /// </summary>
    public string Group { get; set; } = QuartzConstants.Group;

    /// <summary>
    ///     Gets or sets the prefix of the Quartz tables, applied by the <see cref="Stores.IQuartzStore" /> when it creates
    ///     and reads them. Under a new prefix, new empty tables are used.
    /// </summary>
    public string TablePrefix { get; set; } = QuartzConstants.TablePrefix;
}
