---
name: Messaging
order: 8
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/Messaging'
---

# Messaging

A module tells the others that something happened, or asks one of them to do something, without
waiting for it. The message is saved with the data, sent by a Worker through RabbitMQ, then handled
once by each module concerned.

1. The module saves the message in the **outbox**, a table of your database.
2. A Worker sends it to the broker.
3. A Worker receives it, in a queue for each module handling it, and runs the handler. The
   **inbox**, another table, remembers that it is done.

## Messages

A message is a class or a record, written in JSON:

```csharp
// An event: blogs announces it, any module can handle it
public sealed record BlogArchived(Guid BlogId);

// A command: the blogs module handles it
public sealed record RebuildSearchIndex;
```

| Kind    | Meaning            | Handled by                 | Name                               |
| ------- | ------------------ | -------------------------- | ---------------------------------- |
| Event   | Something happened | Every module that wants it | `{publisher}.{type in kebab-case}` |
| Command | Do something       | One module                 | `{handler}.{type in kebab-case}`   |

The name, `blogs.blog-archived`, comes from the id of the module and from the type. Renaming the
type renames the message, and cuts it from its existing queue.

## Sending

The module references **MGremy.Platform.Messaging.Abstractions** and injects `IMessageBus`:

```csharp
using MGremy.Platform.Messaging.Abstractions;

internal sealed class ArchiveBlog : IArchiveBlog
{
    private readonly IMessageBus _bus;
    private readonly AppDbContext _db;

    public ArchiveBlog(AppDbContext db, IMessageBus bus)
    {
        _db = db;
        _bus = bus;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        if (await _db.Blogs.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } blog)
            return ServiceErrorResponse.NotFound(BlogsErrors.NotFound);

        blog.IsArchived = true;
        await _bus.PublishOnSaveAsync(BlogsModule.Id, new BlogArchived(id), ct);

        // Saves the blog and the message in one transaction
        await _db.SaveChangesAsync(ct);

        return new ServiceSuccessResponse();
    }
}
```

| Method                                     | Message | Saved                                        |
| ------------------------------------------ | ------- | -------------------------------------------- |
| `PublishOnSaveAsync(publisherId, message)` | Event   | By the next `SaveChangesAsync` of the caller |
| `SendOnSaveAsync(handlerId, command)`      | Command | By the next `SaveChangesAsync` of the caller |
| `PublishAsync(publisherId, message)`       | Event   | At once                                      |
| `SendAsync(handlerId, command)`            | Command | At once                                      |

- Prefer the `OnSave` methods: the message is saved with the data, or not at all. They need a
  `SaveChangesAsync` of the same `DbContext` afterwards, or the message is never sent.
- The two others save the message in a transaction of their own. Called in a handler that then
  fails, they have already sent it.
- Sending a command to a module that is not active throws an `InvalidOperationException`.

## Handling

The module declares its handlers in its registration. The id given to `Handle` is the publisher of
an event, or the module itself for a command.

```csharp
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Extensions;

internal sealed class BlogArchivedHandler : IMessageHandler<BlogArchived>
{
    private readonly AppDbContext _db;

    public BlogArchivedHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(BlogArchived message, CancellationToken ct)
    {
        await _db.Posts.Where(x => x.BlogId == message.BlogId).ExecuteDeleteAsync(ct);
    }
}

// In the registration of the module
posts.AddConsumers(c => c.Handle<BlogArchived, BlogArchivedHandler>(BlogsModule.Id));
```

- The handler runs in a new scope and in a transaction, saved and committed after it. Use the
  injected `DbContext`, and do not begin a transaction of your own.
- In a Worker, it runs as the actor who published the message
  ([actors](/trellis/back/packages/modules#actors)). It can also run in an API, but the actor is
  lost there: it is always `AnonymousActor`.
- A module has one handler for a message: a second one stops the start.
- The queue is `{module}.on.{message}`: `posts.on.blogs.blog-archived`.

A Worker handles one message of a queue at a time. The configuration of the module raises it, by the
name of the type:

```json
{
  "Modules": {
    "Posts": {
      "Enabled": true,
      "Consumers": { "BlogArchived": { "Parallelism": 4 } }
    }
  }
}
```

## The tables

The outbox and the inbox are in the `DbContext` of the application, with
**MGremy.Platform.Messaging.Storage.EntityFrameworkCore**. Add them to the model, then create a
migration:

```csharp
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext : DbContext
{
    public DbSet<Blog> Blogs => Set<Blog>();
    public DbSet<Post> Posts => Set<Post>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddMessagingTables(o => o.Schema = "messaging");
    }
}
```

| Option of `AddMessagingTables` | Default      | Role                                                         |
| ------------------------------ | ------------ | ------------------------------------------------------------ |
| `Schema`                       | `null`       | Schema of the tables, the one of the `DbContext` when `null` |
| `TablePrefix`                  | `messaging_` | Prefix: `messaging_outbox` and `messaging_inbox`             |

## In the API

An API only writes in the outbox. It needs a storage, and never connects to the broker:

```csharp
using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;

builder.Services.AddMessaging(m => m.UseEntityFrameworkCore<AppDbContext>());
```

`UseEntityFrameworkCore` has one option, `OutboxCleanup`: `Delete` a message once it is sent (the
default), or `Keep` it with the date it was sent, for you to delete.

```csharp
builder.Services.AddMessaging(m => m
    .UseEntityFrameworkCore<AppDbContext>(o => o.OutboxCleanup = OutboxCleanup.Keep));
```

## In the Worker

`AddConsumers` on `AddMessaging` makes the host send the outbox and run the handlers. It needs a
transport, here **MGremy.Platform.Messaging.Transport.RabbitMq**:

```csharp
using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using MGremy.Platform.Messaging.Transport.RabbitMq.Extensions;

builder.Services.AddMessaging(m => m
    .UseEntityFrameworkCore<AppDbContext>()
    .UseRabbitMq(o => o.ConnectionString = builder.Configuration.GetConnectionString("rabbitmq")!)
    .AddConsumers(o => o.Retries = 5));
```

| Option of `AddConsumers` | Default    | Role                                                                                                                      |
| ------------------------ | ---------- | ------------------------------------------------------------------------------------------------------------------------- |
| `Retries`                | 3          | New tries after a first failure                                                                                           |
| `RetryDelay`             | 2 seconds  | Time between two tries                                                                                                    |
| `SendInterval`           | 1 second   | Time before looking again at an empty outbox                                                                              |
| `BatchSize`              | 100        | Most messages claimed from the outbox at once                                                                             |
| `ClaimDuration`          | 30 seconds | Time a Worker holds the messages it claimed, before another one may send them. Keep it longer than the sending of a batch |
| `InboxRetention`         | 30 days    | Time the inbox remembers a handled message                                                                                |

| Option of `UseRabbitMq` | Default  | Role                                           |
| ----------------------- | -------- | ---------------------------------------------- |
| `ConnectionString`      | Required | Address of the broker, `amqp://` or `amqps://` |

`AddMessaging` is called once. It refuses a host without storage, or with `AddConsumers` and no
transport. The broker must be reachable when the Worker starts: its queues are created then.

Several Workers can share the database and the broker, with the same active modules.

## Traces

The handling of a message continues the trace of the request that published it. Export it with
OpenTelemetry:

```csharp
using MGremy.Platform.Messaging;
using OpenTelemetry.Trace;

builder.Services
    .AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(MessagingTelemetryConstants.ActivitySourceName));
```

## Failures

A handler that throws runs again from the start, in a new scope. What it did outside the database,
such as an email, is done again.

When every try failed, the message goes to the error queue, `{queue}.errors`. Nothing reads this
queue: fix the handler, then move the message back to its queue with the tools of RabbitMQ.

## Guarantees and limits

- A message can be delivered twice, but its changes in the database are committed once for each
  queue, as long as the inbox remembers it.
- The order of the messages is not guaranteed.
- A message waits in the outbox while no Worker runs, or while the broker is down.
- A message sent before the queue of its handler exists is lost for that handler. Start the Worker
  that has the new handler before publishing its first message.
- No startup check tells that a module needs `AddMessaging`: without it, `IMessageBus` cannot be
  resolved.
- The names (module, message, queue, actor) are limited to 200 characters by the tables.
