using Quartz;

namespace MGremy.Platform.Scheduling.Quartz.Stores;

/// <summary>
///     Keeps the schedules in PostgreSQL, through the <c>NpgsqlDataSource</c> the application registers, and creates the
///     missing Quartz tables at startup.
/// </summary>
/// <remarks>
///     The application registers its data source, for example with <c>AddNpgsqlDataSource</c>. The tables are created in
///     the default schema of the connection: Quartz creates tables, never a schema.
/// </remarks>
public sealed class PostgresQuartzStore : IQuartzStore
{
    /// <inheritdoc />
    public void Configure(IPersistentStoreBuilder store, QuartzSchedulingOption option)
    {
        store.UsePostgres(options => options.UseRegisteredDataSource = true);
        store.ProvisionSchema();

        // One Worker of the cluster runs each due time, the database holding the locks
        store.UseClustering();
        store.UseSystemTextJsonSerializer();
        store.ConfigureStore(options =>
        {
            options.StoreJobDataAsStrings = true;
            options.TablePrefix = option.TablePrefix;
        });
    }
}
