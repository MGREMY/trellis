# Domains

> **Read this when** you add a domain or an engine, register one in a host, or wonder where a piece
> of a domain belongs.

The caching, the file storage, the realtime signals, the schedules and the messaging follow one
pattern: a module uses a contract and never knows the engine behind it; the host chooses the engine.
Changing Redis for another cache, or the local disk for S3, touches the host only.

## The pattern

Each domain is a folder of `packages/dotnet/Platform` with a contract package and engine packages:

| Part                     | Package                                 | Holds                                                                               |
| ------------------------ | --------------------------------------- | ----------------------------------------------------------------------------------- |
| What the modules see     | `MGremy.Platform.<Domain>.Abstractions` | the service the modules inject, and `module.AddX()` declaring that a module uses it |
| What the host configures | `MGremy.Platform.<Domain>.Abstractions` | `services.AddX(x => ...)`, its builder, and the engine contract                     |
| An engine                | `MGremy.Platform.<Domain>.<Engine>`     | `x.Use<Engine>(o => ...)` on the builder, its options and its implementation        |

The `*.Abstractions` package holds the contracts and what declares them, without any engine, the way
`Microsoft.Extensions.DependencyInjection.Abstractions` does. A module references it only.

```csharp
// Host: the engines, once
builder.Services.AddCaching(c => c.UseFusionCache().WithRedis(o => o.ConnectionString = redis));
builder.Services.AddStorage(s => s
    .UseLocalDisk(o => o.Path = "/data/files")
    .Add("documents", d => d.UseS3(o => { o.Bucket = "documents"; o.ServiceUrl = s3; /* keys */ })));

// Registration of the module (Blogs.Services): what it uses, whatever the engine
extension(IModuleBuilder blogs)
{
    public IModuleBuilder AddBlogs() => blogs.AddCache().AddStorage().AddStorage("documents");
}

// Code of the module: the services are keyed by the module id
public BlogImport(
    [FromKeyedServices(BlogsModule.Id)] ICacheService cache,
    [FromKeyedServices(BlogsModule.Id)] IFileStorageService files)
```

## The domains

| Domain     | Host                                                                               | Engines                                       | Module                                                  | The module injects                                                     |
| ---------- | ---------------------------------------------------------------------------------- | --------------------------------------------- | ------------------------------------------------------- | ---------------------------------------------------------------------- |
| Caching    | `AddCaching(c => c.UseFusionCache().WithRedis(...))`                               | FusionCache (memory), + Redis (L2, backplane) | `AddCache()`                                            | `[FromKeyedServices(id)] ICacheService`                                |
| Storage    | `AddStorage(s => s.UseLocalDisk(...).Add(name, ...))`                              | local disk, S3                                | `AddStorage(name?)`                                     | `[FromKeyedServices(id)] IFileStorageService` or `IFileStorageFactory` |
| Realtime   | `AddRealtime(r => r.UseRedis(...))`                                                | Redis publish/subscribe                       | nothing                                                 | `IRealtimeSignal` (channels shared by the whole application)           |
| Scheduling | `AddScheduling(s => s.UseQuartz(...))`                                             | Quartz.NET, in memory or in the database      | `AddSchedules(s => s.Run<T>(cron))`                     | nothing: the scheduler runs its tasks                                  |
| Messaging  | `AddMessaging(m => m.UseEntityFrameworkCore<T>().UseRabbitMq(...).AddConsumers())` | EF Core (outbox, inbox), RabbitMQ             | `AddConsumers(c => c.Handle<TMessage, THandler>(from))` | `IMessageBus`                                                          |

Details of each: [caching](caching.md), [storage](storage.md), [realtime](realtime.md),
[scheduling](scheduling.md), [messaging](messaging.md).

## Rules

- **One call per host.** `AddCaching`, `AddStorage`, `AddRealtime` and `AddMessaging` throw when
  called twice, and when no engine was chosen. Calling them is the decision of the host: a module
  never calls them.
- **What belongs to a module stays in the module.** Each module gets its own cache (keys and tags
  prefixed with its id), its own folder or key prefix in every storage, its own queues. A module
  cannot reach what another module stored.
- **Declared everywhere, run where it can.** A module declares its schedules and its consumers in
  every host. Only a host with a scheduler (`AddScheduling`) runs the schedules, and only a host
  receiving messages (`AddConsumers` of the messaging) runs the handlers. The API and the Worker
  keep one declaration of the modules.
- **A missing engine stops the start.** A module using a cache or a storage the host did not
  configure makes the host refuse to start (`IStartupCheck` of the domain), listing the modules
  concerned ([startup checks](platform.md#startup-checks)).
- **The options are checked at start.** Each engine validates its options with `ValidateOnStart`: an
  empty connection string or bucket stops the start instead of failing on the first use.
- **The engine contract is internal to the domain.** `ICacheEngine`, `IFileStorageEngine`, the
  outbox and inbox stores and the transport of the messaging are implemented by the engines and
  never injected by a module.

## Adding an engine

1. Create `MGremy.Platform.<Domain>.<Engine>` referencing the `*.Abstractions` of the domain
   ([adding a package](overview.md#adding-a-package)).
2. Add a `Use<Engine>(Action<<Engine>Option>)` in an `extension(I<Domain>Builder builder)` block: it
   registers the options with `ValidateOnStart` and the implementation of the engine contract.
3. Test it against the real service in a container, with the same behaviours as the other engines of
   the domain ([tests](tests.md)).

## Adding a domain

1. `MGremy.Platform.<Domain>.Abstractions`: the service of the modules, the engine contract, the
   builder of the host (`I<Domain>Builder` exposing `Services`) and its `Add<Domain>`, and the
   `extension(IModuleBuilder module)` declaring that a module uses it.
2. The checks: what `Add<Domain>` alone can tell at its end (no engine, called twice), what needs
   both the host and the modules in an `IStartupCheck` added by the module declaration.
3. At least one engine package, then the test projects of both (`Platform/<Domain>/` under
   `packages/dotnet/tests/`), with a fake engine for the contract tests.
