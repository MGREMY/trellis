# Scheduling

> **Read this when** you run code of a module on a cron, or change the scheduler.

A module declares the tasks it runs on a schedule; the host with a scheduler runs them. The module
declares them in every host, the API included: only the host that calls `AddScheduling` (the Worker)
runs them ([domains](domains.md#rules)).

| Package                                   | Content                                                                                             |
| ----------------------------------------- | --------------------------------------------------------------------------------------------------- |
| `MGremy.Platform.Scheduling.Abstractions` | `IScheduledTask`, `module.AddSchedules(...)`, `services.AddScheduling(...)`, `ScheduleRegistration` |
| `MGremy.Platform.Scheduling.Quartz`       | `UseQuartz(...)`: Quartz.NET, in memory or in a database                                            |

## Module

```csharp
blogs.AddSchedules(s => s
    .Run<NightlyCleanup>("0 3 * * *")
    .Send<RebuildSearchIndex>("*/30 * * * *"));

internal sealed class NightlyCleanup : IScheduledTask
{
    private readonly AppDbContext _db;

    public NightlyCleanup(AppDbContext db)
    {
        _db = db;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        await _db.Drafts.Where(x => x.CreatedAt < DateTime.UtcNow.AddDays(-30)).ExecuteDeleteAsync(ct);
    }
}
```

- `Run<TTask>(cron)` runs an `IScheduledTask`, resolved in a new scope at each run.
- `Send<TCommand>(cron)` (from `MGremy.Platform.Messaging.Abstractions`) sends a command to the
  module through the messaging: the work runs in a handler, with its retries
  ([messaging](messaging.md)).
- `Schedule<T>(cron, run)` is what both rely on: a package adding a kind of task uses it.
- A task runs as the system: `ICurrentActor` is a `SystemActor` named after the task.
- The name of a task is `{id}.{kebab}` (`blogs.nightly-cleanup`). Scheduling the same one twice is a
  startup problem of the module.

The cron of a task can be changed per environment, by the name of its type:

```json
{ "Modules": { "Blogs": { "Schedules": { "NightlyCleanup": "0 4 * * *" } } } }
```

## Host

```csharp
// In memory: a single Worker
builder.Services.AddScheduling(s => s.UseQuartz());

// In PostgreSQL: several Workers, each due time runs once, a missed run is caught up
builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddScheduling(s => s.UseQuartz(o => o.Store = new PostgresQuartzStore()));
```

| `QuartzSchedulingOption` | Default              | Does                                                                                                        |
| ------------------------ | -------------------- | ----------------------------------------------------------------------------------------------------------- |
| `Store`                  | `null` (memory)      | the database of the schedules; `PostgresQuartzStore`, or an `IQuartzStore` of your own for another database |
| `SchedulerName`          | `QuartzScheduler`    | the name shared by every Worker of the cluster                                                              |
| `Group`                  | `scheduled-commands` | the group of every job the package owns                                                                     |
| `TablePrefix`            | `quartz_`            | the prefix of the Quartz tables                                                                             |

- With a store, the Workers sharing the database form a cluster: one of them runs each due time, and
  a run missed while every Worker was down is caught up once. At start, the stored schedules are
  brought in line with the declared ones: a task no module declares any more is deleted.
- `PostgresQuartzStore` uses the `NpgsqlDataSource` of the application and creates the missing
  Quartz tables at start, in the default schema of the connection.
- Without a store, each Worker runs every task, and a missed run is lost.
- When the host stops, the token of the running tasks is cancelled, then the host waits for them.

## Cron

Five fields (minute, hour, day of month, month, day of week), read in UTC. Every cron is checked at
start, its values included: `99 * * * *` stops the start even though Quartz accepts it. The day of
week goes from 0 to 7, both meaning Sunday.

## Pitfalls

- Choose `SchedulerName`, `Group` and `TablePrefix` before the first deployment: changing one on a
  database that holds schedules does not move them. A new group leaves the old jobs running, so
  their command is sent twice until they are deleted by hand.
- A host without `AddScheduling` silently ignores the schedules: that is how the API declares them
  without running them.
- `UseQuartz` twice throws.
