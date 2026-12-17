---
name: Scheduling
order: 7
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/Scheduling'
---

# Scheduling

A module declares the tasks it runs on a cron. The host with a scheduler runs them, with Quartz.NET.

## In a module

The module references **MGremy.Platform.Scheduling.Abstractions**. A task implements
`IScheduledTask` and is resolved in a new scope at each run:

```csharp
using MGremy.Platform.Scheduling.Abstractions;

internal sealed class NightlyCleanup : IScheduledTask
{
    private readonly AppDbContext _db;

    public NightlyCleanup(AppDbContext db)
    {
        _db = db;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        var limit = DateTimeOffset.UtcNow.AddYears(-1);

        await _db.Blogs.Where(x => x.IsArchived && x.CreatedAt < limit).ExecuteDeleteAsync(ct);
    }
}
```

```csharp
blogs.AddSchedules(s => s.Run<NightlyCleanup>("0 3 * * *"));
```

| Method                   | Does                                                                           |
| ------------------------ | ------------------------------------------------------------------------------ |
| `Run<TTask>(cron)`       | Runs an `IScheduledTask`, which it also registers                              |
| `Send<TCommand>(cron)`   | Sends a command to the module, from **MGremy.Platform.Messaging.Abstractions** |
| `Schedule<T>(cron, run)` | Runs a delegate, named after `T`                                               |

`Send` gives the work the retries of the [messages](/trellis/back/packages/messaging). The host that
runs the schedules then needs `AddMessaging` too:

```csharp
blogs
    .AddConsumers(c => c.Handle<RebuildSearchIndex, RebuildSearchIndexHandler>(BlogsModule.Id))
    .AddSchedules(s => s.Send<RebuildSearchIndex>("*/30 * * * *"));
```

A task is named `{module}.{type in kebab-case}`, such as `blogs.nightly-cleanup`. The same name
twice stops the start. In a Worker, the task runs as a `SystemActor` with this name
([actors](/trellis/back/packages/modules#actors)). It can also run in an API, but the actor is lost
there: it is always `AnonymousActor`.

## Cron

A cron has five fields: minute, hour, day of month, month, day of week. It is read in **UTC**. The
day of week goes from 0 to 7, both meaning Sunday; names such as `MON-FRI` are accepted. An invalid
cron stops the start of the host that runs the schedules.

The configuration can replace the cron of a task, by the name of its type:

```json
{
  "Modules": {
    "Blogs": {
      "Enabled": true,
      "Schedules": { "NightlyCleanup": "0 4 * * *" }
    }
  }
}
```

## In a host

Every host declares the same modules with their tasks. Only the one that calls `AddScheduling` runs
them: call it in a Worker, not in the API.

With **MGremy.Platform.Scheduling.Quartz**, in memory, for a single Worker:

```csharp
builder.Services.AddScheduling(s => s.UseQuartz());
```

In PostgreSQL, for one or several Workers:

```csharp
using System.Data.Common;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Quartz.Extensions;
using MGremy.Platform.Scheduling.Quartz.Stores;
using Npgsql;

builder.Services.AddSingleton<DbDataSource>(_ =>
    NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("database")!));
builder.Services.AddScheduling(s => s.UseQuartz(o => o.Store = new PostgresQuartzStore()));
```

`PostgresQuartzStore` takes its connections from the registered `DbDataSource`, and creates its
missing tables when the host starts, in the default schema of the connection.

| Option of `UseQuartz` | Default              | Role                                                                 |
| --------------------- | -------------------- | -------------------------------------------------------------------- |
| `Store`               | `null`               | Where the schedules are: in memory when `null`, or an `IQuartzStore` |
| `SchedulerName`       | `QuartzScheduler`    | Name shared by every Worker of the application                       |
| `Group`               | `scheduled-commands` | Quartz group of the tasks                                            |
| `TablePrefix`         | `quartz_`            | Prefix of the Quartz tables                                          |

Choose the three names before the first deployment: a change does not move the stored schedules.
With another `Group`, the old schedules keep running next to the new ones.

For another database, implement `IQuartzStore`: its `Configure` method receives the persistent store
builder of Quartz and these options.

## Guarantees and limits

|                                        | In memory                | In PostgreSQL                  |
| -------------------------------------- | ------------------------ | ------------------------------ |
| Several Workers                        | Each one runs every task | One of them runs each due time |
| Run missed while every Worker was down | Lost                     | Caught up once                 |
| Task no module declares any more       | Not run                  | Deleted at the next start      |

- A run that fails is logged and not tried again: the task runs at its next due time. Use `Send` for
  retries.
- A run longer than its interval overlaps the next one.
- When the host stops, it cancels the token of the running tasks, then waits for them to end. A
  cancelled run is not started again: the task runs at its next due time.
- A host without `AddScheduling` ignores the schedules, without a warning.
