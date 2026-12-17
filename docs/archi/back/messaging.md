# Messaging

> **Read this when** you publish or handle a message between modules, or change the storage or the
> transport of the messaging.

A module asks another one for data by calling its services, through the interfaces of its
`X.Abstractions` ([calling another module](../common/modules.md#calling-another-module)). The
messaging is for the other direction: telling the modules that something happened, or asking one of
them to do something, without waiting for it and without sharing a transaction.

A message is saved in an outbox with the data that caused it, sent to a broker by a Worker, then
handled once per module through an inbox, tried again on failure, and moved to an error queue when
every try failed.

| Package                                                 | Content                                                                                                                      |
| ------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- |
| `MGremy.Platform.Messaging.Abstractions`                | `IMessageBus`, `IMessageHandler<T>`, `module.AddConsumers(...)`, `Send<TCommand>(cron)`, the storage and transport contracts |
| `MGremy.Platform.Messaging`                             | `services.AddMessaging(...)`: the bus, the outbox sender, the receiver, the inbox cleaner                                    |
| `MGremy.Platform.Messaging.Storage.EntityFrameworkCore` | `UseEntityFrameworkCore<TDbContext>()`: the outbox and the inbox in the `DbContext` of the application                       |
| `MGremy.Platform.Messaging.Transport.RabbitMq`          | `UseRabbitMq(...)`: the broker                                                                                               |

## Events and commands

| Kind    | Sent with                                                                 | Name of the message   | Handled by                                            |
| ------- | ------------------------------------------------------------------------- | --------------------- | ----------------------------------------------------- |
| event   | `PublishOnSaveAsync` / `PublishAsync` with the id of the publisher        | `{publisher}.{kebab}` | every module that handles it, each from its own queue |
| command | `SendOnSaveAsync` / `SendAsync` with the id of the module that handles it | `{handler}.{kebab}`   | that module                                           |

- The `OnSave` methods save the message with the changes of the caller, by its next
  `SaveChangesAsync`: no message if the save fails, no saved change without its message. Use them
  whenever the caller saves something.
- `PublishAsync` and `SendAsync` save the message at once: for a caller with nothing to save, such
  as a schedule.
- A message is a class serialized in JSON (`JsonSerializerOptions.Web`). It belongs to the
  `X.Contracts` of its module ([modules](../common/modules.md#a-back-module)), with the type name
  that gives its name on the wire: renaming the type renames the message.

## Module

```csharp
// Publisher (Users): with the deletion of the user
await _bus.PublishOnSaveAsync(UsersModule.Id, new UserDeleted(user.Id), ct);
await _db.SaveChangesAsync(ct);

// Consumer (Blogs): declared in its registration
blogs.AddConsumers(c => c
    .Handle<UserDeleted, UserDeletedHandler>(UsersModule.Id)
    .Handle<RebuildSearchIndex, RebuildSearchIndexHandler>(BlogsModule.Id));

internal sealed class UserDeletedHandler : IMessageHandler<UserDeleted>
{
    private readonly AppDbContext _db;

    public UserDeletedHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(UserDeleted message, CancellationToken ct)
    {
        await _db.Blogs.Where(x => x.OwnerId == message.UserId).ExecuteDeleteAsync(ct);
    }
}
```

- `Handle<TMessage, THandler>(publisherId)`: the id is the module the name of the message belongs
  to, the publisher of an event, the module itself for a command.
- The queue of a handler is `{handler}.on.{message}` (`blogs.on.users.user-deleted`). A module
  handles a message once: a second handler of the same queue is a startup problem.
- A handler runs in a new scope, in a transaction committed after it, as the actor who started the
  chain (the user of the request that published it), in the trace of the publisher.
- The host exports these traces by adding `MessagingTelemetryConstants.ActivitySourceName` to
  OpenTelemetry (`AddSource`).
- A message delivered again is ignored: the inbox remembers it for `InboxRetention`.
- A failure runs the handling again from the start, in a new scope: what it did outside the database
  (an email) is done again. Never begin a transaction of your own; savepoints are fine.
- The messages of a queue are handled one at a time by default. Raise it per message type:

```json
{ "Modules": { "Blogs": { "Consumers": { "UserDeleted": { "Parallelism": 4 } } } } }
```

## Host

```csharp
// API: sends only
builder.Services.AddMessaging(m => m.UseEntityFrameworkCore<AppDbContext>());

// Worker: sends the outbox and handles the queues
builder.Services.AddMessaging(m => m
    .UseEntityFrameworkCore<AppDbContext>()
    .UseRabbitMq(o => o.ConnectionString = builder.Configuration.GetConnectionString("rabbitmq")!)
    .AddConsumers(o => o.Retries = 5));
```

- `AddMessaging` throws when called twice, without a storage, or with `AddConsumers` but no
  transport.
- `AddConsumers` of the messaging makes the host a Worker: it starts the receiver (first, so the
  queues exist before anything is sent), the outbox sender and the inbox cleaner. Without it, the
  host only writes to the outbox, and the handlers declared by its modules never run.

| `MessagingOption` | Default | Does                                                                         |
| ----------------- | ------- | ---------------------------------------------------------------------------- |
| `Retries`         | 3       | tries after the first failure, before the error queue                        |
| `RetryDelay`      | 2 s     | wait between two tries                                                       |
| `SendInterval`    | 1 s     | wait before reading an empty outbox again                                    |
| `BatchSize`       | 100     | messages sent per read                                                       |
| `ClaimDuration`   | 30 s    | how long a Worker holds the messages it claimed before another may send them |
| `InboxRetention`  | 30 days | how long the inbox remembers a handled message                               |

## Storage

The outbox and the inbox are tables of the `DbContext` of the application, created by its
migrations:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.AddMessagingTables(o => o.Schema = "messaging");
}
```

- `MessagingTablesOption`: `Schema` (the default one when `null`) and `TablePrefix` (`messaging_`).
  Choose them before the first migration: a change is a migration moving the tables.
- `EntityFrameworkCoreStorageOption.OutboxCleanup`: `Delete` a sent message (default) or `Keep` it.
- It depends on EF Core Relational only: any relational database works.

## Transport

`UseRabbitMq` takes an `amqp://` or `amqps://` address. The topology is declared by the transport:
one exchange per module, one queue per handler and message, one error queue per queue
(`{queue}.errors`, bound to the `messaging.errors` exchange). Each send is confirmed by the broker:
a message lost on the way stays in the outbox and is sent again. The actor and the trace of the
publisher travel in the headers `initiated-by` and `origin-traceparent`.

## Pitfalls

- A message sent before its queue exists is lost: start a Worker (which declares the queues) before
  the first message of a new handler.
- `MessageNames` (`{id}.{kebab}`) and the queue names are the contract on the wire: changing a type
  name or a module id cuts the existing queues off from their messages.
- A message in an error queue is never delivered again by itself: move it back by hand once the
  handler is fixed.
- An `OnSave` message is added to the `DbContext` given to `UseEntityFrameworkCore<T>`, in the scope
  of the caller: only the `SaveChangesAsync` of that context saves it, and without one it is never
  sent.
