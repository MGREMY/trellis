using Quartz;

namespace MGremy.Platform.Scheduling.Quartz.Stores;

/// <summary>
///     Configures the database Quartz keeps its schedules in. The package provides <see cref="PostgresQuartzStore" />; an
///     application on another database implements this interface for it.
/// </summary>
public interface IQuartzStore
{
    /// <summary>
    ///     Configures the persistent store of Quartz: the database engine, where its connections come from, the
    ///     clustering, the serialization and the prefix of the tables.
    /// </summary>
    /// <param name="store">The persistent store of Quartz.</param>
    /// <param name="option">The names chosen by the application, such as the prefix of the tables.</param>
    void Configure(IPersistentStoreBuilder store, QuartzSchedulingOption option);
}
