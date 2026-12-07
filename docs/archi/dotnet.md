# .NET packages

> **Read this when** you add or change a .NET package, its tests, a `Directory.*.props` file, a
> NuGet dependency, or the pagination generator.

The `MGremy.*` NuGet packages live in `packages/dotnet`. Nx drives them through the official
[`@nx/dotnet`](https://nx.dev/docs/technologies/dotnet/introduction) plugin: it reads the `.csproj`
files with MSBuild and infers the projects, their dependencies and their targets. The only
`project.json` files are the ones of the published packages, holding their release configuration
([release](ci-and-release.md#net-version-actions)).

## Layout

```
MGremy.slnx                              Solution (Rider opens it): folders Packages, Tests, Sandbox
global.json                              .NET SDK 11.0.100 (latestFeature), Microsoft.Testing.Platform runner
packages/dotnet/
├── Directory.Build.props                Shared settings: net11.0, nullable, XML docs, version, package metadata, Nx tags
├── Directory.Packages.props             Central package management: every NuGet version
├── MGremy.Specifications/               NuGet MGremy.Specifications: composable specifications (expression trees)
├── MGremy.Pagination/                   Runtime types of the generator (namespace MGremy.Pagination), not packed alone
├── MGremy.Pagination.Generator/         NuGet MGremy.Pagination.Generator: Roslyn source generator (netstandard2.0)
├── MGremy.Platform.Abstractions/        NuGet MGremy.Platform.Abstractions: contracts of the platform (modules, services, actors, messaging, cache...)
├── MGremy.Platform/                     NuGet MGremy.Platform: composes the modules in any host (activation, checks, schemas, versioned save)
├── MGremy.Platform.AspNetCore/          NuGet MGremy.Platform.AspNetCore: serves the modules over HTTP (routes, versions, OpenAPI, permissions, problems)
├── MGremy.Platform.Caching/             NuGet MGremy.Platform.Caching: one cache per module (FusionCache, Redis)
├── MGremy.Platform.Storage/             NuGet MGremy.Platform.Storage: file storage on the local disk
├── MGremy.Platform.Realtime.Redis/      NuGet MGremy.Platform.Realtime.Redis: realtime signals on Redis publish/subscribe
├── MGremy.Platform.Scheduling.Quartz/   NuGet MGremy.Platform.Scheduling.Quartz: schedules of the modules on Quartz.NET and PostgreSQL
├── MGremy.Platform.Messaging.Brighter/  NuGet MGremy.Platform.Messaging.Brighter: message bus, outbox, inbox and consumers on Brighter and RabbitMQ
└── tests/
    ├── Directory.Build.props            Test settings: not packable, no XML docs, xUnit v3 stack for *.Tests
    ├── testconfig.json                  coverlet.MTP settings (Cobertura)
    ├── MGremy.Tests.Shared/             Test infrastructure: categories, conventions, PostgreSQL container, database
    ├── MGremy.Platform.TestModules.Samples.*/  Fixture module "samples" (Contracts, Abstractions, Services, Host) of the platform tests
    ├── MGremy.Platform.Abstractions.Tests/
    ├── MGremy.Platform.Tests/
    ├── MGremy.Platform.AspNetCore.Tests/
    ├── MGremy.Platform.Caching.Tests/
    ├── MGremy.Platform.Storage.Tests/
    ├── MGremy.Platform.Realtime.Redis.Tests/
    ├── MGremy.Platform.Scheduling.Quartz.Tests/
    ├── MGremy.Platform.Messaging.Brighter.Tests/
    ├── MGremy.Specifications.Tests/
    └── MGremy.Pagination.Generator.Tests/
```

`nx.json` has two `@nx/dotnet` entries: `packages/dotnet/**`, whose tests collect the coverage, and
`apps/sandbox-back/**`, whose tests do not (the sandbox stays out of Codecov). .NET projects
elsewhere are not seen by Nx.

## Sandbox

`apps/sandbox-back` is a minimal backend for local development, tried together with
`apps/sandbox-front` (`pnpm exec nx serve sandbox-front`, port 4300):

```
apps/sandbox-back/
├── Directory.Build.props         net11.0, not packable, NxTag dotnet + sandbox (no XML docs enforced)
├── Directory.Packages.props      Central package management of the sandbox
├── Sandbox.Api/                  ASP.NET Core minimal API, GET /health; references the packages
├── Sandbox.AppHost/              Aspire AppHost (Aspire.AppHost.Sdk 17)
├── Sandbox.ServiceDefaults/      Logs, OpenTelemetry and health checks of every host, without ASP.NET Core
├── Sandbox.ServiceDefaults.Http/ Its HTTP part: ASP.NET Core instrumentation and health endpoints
├── Host/Sandbox.Host.Gateway/    BFF: OIDC session, CSRF, reverse proxy (a socket from another origin is refused)
└── Tests/                        Tests of the sandbox and their shared infrastructure
```

It was written by hand (no .NET template exists yet), see [sandboxes](sandboxes.md).

`Sandbox.Api` references `MGremy.Specifications`, `MGremy.Pagination` and, as an analyzer
(`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`), `MGremy.Pagination.Generator`.

```bash
dotnet run --project apps/sandbox-back/Sandbox.AppHost                          # Aspire dashboard
dotnet run --project apps/sandbox-back/Sandbox.Api --urls http://localhost:5199 # API alone
```

The AppHost never launches the front: front and back are two separate processes (never add
`AddNpmApp`, `AddJavaScriptApp` or `AddViteApp`). The sandboxes are not in the Nx release, not in
Codecov and not in the documentation. They are in the solution (folder `/Sandbox/`) and in Nx
(`Sandbox.Api`, `Sandbox.AppHost`: `build`, `clean`, `watch`).

## Commands

Restore once (and after any change of a `.csproj` or of a `Directory.*.props`) before running Nx:
the inferred targets run `dotnet build --no-restore` and `dotnet test --no-restore`.

```bash
dotnet restore MGremy.slnx
pnpm exec nx show projects
pnpm exec nx run-many -t build test pack -p 'MGremy.*'
pnpm exec nx test MGremy.Pagination.Generator.Tests
```

| Nx project                                 | Targets                                            |
| ------------------------------------------ | -------------------------------------------------- |
| `MGremy.Specifications`                    | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Pagination`                        | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Pagination.Generator`              | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Abstractions`             | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform`                          | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.AspNetCore`               | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Caching`                  | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Storage`                  | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Realtime.Redis`           | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Scheduling.Quartz`        | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Messaging.Brighter`       | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Tests.Shared`                      | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.TestModules.Samples.*`    | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Abstractions.Tests`       | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.Tests`                    | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.AspNetCore.Tests`         | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.Caching.Tests`            | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.Storage.Tests`            | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.Realtime.Redis.Tests`     | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.Scheduling.Quartz.Tests`  | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Platform.Messaging.Brighter.Tests` | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Specifications.Tests`              | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Pagination.Generator.Tests`        | `build`, `build:release`, `test`, `clean`, `watch` |

`pack` builds in Release and writes the `.nupkg` files to `dist/packages/dotnet`
(`PackageOutputPath`). Only the published packages produce one: the other projects are
`IsPackable=false`, so their `pack` does nothing. They are released with the npm packages, with the
same version ([release](ci-and-release.md#release)).

The tests can also run without Nx, like in any .NET repository:

```bash
dotnet test --solution MGremy.slnx                            # every test (Docker required)
dotnet test --solution MGremy.slnx --filter-trait "Category=Unit"   # unit tests only, no Docker
dotnet test --solution MGremy.slnx --coverlet                 # with Cobertura coverage
```

Through Nx, the `test` target always collects the coverage, into
`coverage/packages/dotnet/<test project>/` (target options of the `@nx/dotnet` entry of `nx.json`,
see [tests](tests.md#coverage)). Those args assume a test project in `packages/dotnet/tests/`.

## Conventions

- **Settings**: `packages/dotnet/Directory.Build.props` holds every shared setting. A `.csproj` only
  declares what is specific to it (package id, description, tags, references). Project names,
  assembly names and root namespaces are `MGremy.<Name>`.
- **Versions**: central package management (`Directory.Packages.props`). A `PackageReference` never
  carries a `Version`; add a `PackageVersion` instead.
- **Package version**: a single `<Version>` in `Directory.Build.props`, the same as the npm packages
  (`packages/angular/*/package.json`). `nx release` bumps both: never change it by hand.
- **XML docs**: every public API has an XML doc comment (`CS1591` is an error in the packages). It
  says what the API does (purpose, parameters, return value, exceptions), never how it is
  implemented. Test projects are exempt.
- **Nx tags**: `NxTag` items of `Directory.Build.props` give every .NET project the `dotnet` and
  `scope:dotnet` tags (a `dotnet` project only depends on `dotnet` projects, `eslint.config.mjs`).
- **Code**: file-scoped namespaces matching the folder, `sealed` classes unless designed for
  inheritance, explicit constructors with `private readonly` fields, C# 14 `extension` blocks for
  new extension methods.

## Tests

The conventions are the ones of the `MyApp` backend template:

- xUnit v3 on Microsoft.Testing.Platform, Shouldly, NSubstitute, Testcontainers (PostgreSQL),
  Respawn, coverlet.MTP. `tests/Directory.Build.props` gives every `*.Tests` project these packages,
  the reference to `MGremy.Tests.Shared` and the global usings.
- One `public sealed partial class <Class>Tests` per tested class, one file per kind
  (`<Class>.Unit.cs`, `<Class>.Integration.cs`), each holding a nested `Unit` / `Integration` class
  with `[Trait(TestCategory.Name, TestCategory.Xxx)]`. The convention test of each project
  (`Conventions/TestConvention.Unit.cs`) enforces it.
- Names: `Method_Context_ExpectedResult`. Pass `TestContext.Current.CancellationToken` to async
  calls.
- Integration tests run on a PostgreSQL container (`ContainersFixture`, started lazily: a
  `Category=Unit` run needs no Docker) and join the `Database` collection.
- A test asserts the expected behaviour and is never skipped.
- Integration tests of the platform give each test a database of its own on the container
  (`TestDatabase`), because their models create different schemas.
- The HTTP tests of `MGremy.Platform.AspNetCore` run on a `TestServer` (no Docker, category
  `Functional`) with a header-driven authentication and a fake `ICurrentUser`.
- What a host loads cannot be observed from the test process, where an earlier test may have loaded
  it: `MGremy.Platform.Tests` runs the host of the samples fixture in a fresh process and reads the
  assemblies it printed.

## Pagination generator

`MGremy.Pagination.Generator` generates filtering, sorting and paging for the entities marked with
`[PaginationHandlerFor<TEntity>]`. It is neutral: it knows no namespace of the consumer.

| What                                                                                     | Where                                                    |
| ---------------------------------------------------------------------------------------- | -------------------------------------------------------- |
| `[PaginationHandlerFor<TEntity>]` (internal, generated in the consumer)                  | namespace `MGremy.Pagination`                            |
| `PaginationRequest`, `FilterRequest`, `SortRequest`, `InvalidPaginationRequestException` | `MGremy.Pagination.dll`, in `lib/net11.0` of the package |
| `{Entity}PaginationExtensions.ProcessPaginationRequest(...)` (public)                    | namespace of each class carrying the attribute           |
| `{Entity}FilterBuilder`, `FilterExpressionHelper` (internal)                             | namespace `MGremy.Pagination.Generated.Filtering`        |

Navigations are followed into classes of the assembly of the root entity only. The generated code
calls EF Core (`CountAsync`): the consumer references EF Core.

The runtime types are a real assembly rather than generated source so that they can be shared: a
contracts project can expose `PaginationRequest` while another project runs the generator. For the
same reason the package is not a `DevelopmentDependency`: a development dependency is restored
without its compile assets and is not declared as a dependency of a consuming package.

```csharp
using MGremy.Pagination;

[PaginationHandlerFor<User>]
public sealed class UserGet(AppDbContext db)
{
    public Task<List<User>> ExecuteAsync(PaginationRequest request, CancellationToken ct) =>
        db.Users.ProcessPaginationRequest(request, out _).ToListAsync(ct);
}
```

The package holds `analyzers/dotnet/cs/MGremy.Pagination.Generator.dll` (no Roslyn dependency) and
`lib/net11.0/MGremy.Pagination.dll` with its XML docs. Check it with
`unzip -l dist/packages/dotnet/MGremy.Pagination.Generator.<version>.nupkg`.

Diagnostics: `PAG001` (two properties with the same normalized name), `PAG002` (extensions class
suffixed), tracked in `AnalyzerReleases.*.md`. To read the generated code, build the consumer with
`-p:EmitCompilerGeneratedFiles=true` and look under its `obj/<configuration>/<tfm>/generated/`.

## Platform packages

Packages for a modular monolith: its modules are activated by the configuration, and the hosts (an
API, a Worker, a migrator) only compose them.

| Package                              | Depends on                        | Content                                                                      |
| ------------------------------------ | --------------------------------- | ---------------------------------------------------------------------------- |
| `MGremy.Platform.Abstractions`       | the DI abstractions of .NET       | The contracts, with no logic                                                 |
| `MGremy.Platform`                    | Abstractions, EF Core Relational  | Composition of the modules in any host, data helpers                         |
| `MGremy.Platform.AspNetCore`         | Platform, ASP.NET Core            | HTTP: routes, versions, OpenAPI, permissions, problems                       |
| `MGremy.Platform.Caching`            | Platform, FusionCache             | One cache per module on FusionCache: memory, Redis and a backplane           |
| `MGremy.Platform.Storage`            | Abstractions                      | File storage on the local disk                                               |
| `MGremy.Platform.Realtime.Redis`     | Abstractions, StackExchange.Redis | Realtime signals on Redis publish/subscribe                                  |
| `MGremy.Platform.Scheduling.Quartz`  | Platform, Quartz.NET, Npgsql      | Sends the scheduled commands of the modules, on Quartz.NET and PostgreSQL    |
| `MGremy.Platform.Messaging.Brighter` | Platform, Brighter, Npgsql        | Message bus and consumers on Brighter: PostgreSQL outbox and inbox, RabbitMQ |

### MGremy.Platform.Abstractions

The contracts shared by the modules and by the hosts that compose them, and no logic: no ASP.NET
Core, no EF Core, no messaging or caching library. One folder per concern, the folder being the
namespace:

| Namespace                                | Content                                                                    |
| ---------------------------------------- | -------------------------------------------------------------------------- |
| `MGremy.Platform.Abstractions.Modules`   | `IModuleDefinition`, `ModuleStatus`, `IModuleState`, `IOptionalService<T>` |
| `MGremy.Platform.Abstractions.Services`  | `IServiceAsync`, `ServiceResponse`, `ServiceErrorResponse` and its errors  |
| `MGremy.Platform.Abstractions.Errors`    | `PlatformErrors`: stable snake_case codes shared by every module           |
| `MGremy.Platform.Abstractions.Actors`    | `Actor` (user, system, anonymous), `ICurrentActor`                         |
| `MGremy.Platform.Abstractions.Messaging` | `IMessageBus`, `IMessageHandler<T>`, `IConsumersBuilder`                   |
| `MGremy.Platform.Abstractions.Realtime`  | `IRealtimeSignal`                                                          |
| `MGremy.Platform.Abstractions.Caching`   | `ICacheService`, `CacheResult<T>`                                          |
| `MGremy.Platform.Abstractions.Storage`   | `IFileStorageService`                                                      |

Implementations live in other packages, chosen by each host.

### MGremy.Platform

| Namespace                   | Content                                                                               |
| --------------------------- | ------------------------------------------------------------------------------------- |
| `MGremy.Platform`           | `PlatformStartupException`: every problem found at startup, one sentence each         |
| `MGremy.Platform.Modules`   | `AddModules`, `ModulesBuilder`, `ModuleCatalog`, `ModuleNames`, `AddModuleOwnership`  |
| `MGremy.Platform.Messaging` | `MessageHandlerRegistration`, `ScheduleRegistration`: what the active modules consume |
| `MGremy.Platform.Data`      | `UseModuleSchemas`, `SaveVersionedAsync`                                              |

`AddModules` is the only entry point. It reads `Modules:<Id>:Enabled` for each declared module
(`blog-posts` is `Modules:BlogPosts`), checks them all, then runs the delegates of the active ones:

- The checks list every problem in one `PlatformStartupException`: id format (`^[a-z][a-z0-9-]*$`),
  unique ids and configuration sections, reserved ids (`modules`, `health`), `Requires` and
  `Optional` that are declared and not core, `Requires` that are active, permissions looking like
  `<id>:<action>`, a valid `Enabled`, then the entities, queues and jobs claimed twice.
- A disabled module is absent: its delegates never run, so it has no service, handler, schedule,
  ownership or endpoint, and its implementation assembly is never loaded. A core module (`Core`) is
  always active, a remote one (`Remote`) is reached through a client registered by the host.
- Each module receives its own configuration section only. The order of declaration is free.
- `IModuleState` and `IOptionalService<T>` find the module of a type by the name of its assembly:
  `X.Contracts` and `X.Abstractions` belong to the module whose definition is in one of them.
- The host builds its container with `ValidateOnBuild` and `ValidateScopes` in every environment,
  and refuses to start when a `DbContext` has pending migrations (checked when the host starts, so
  that the EF Core tools, which only build it, still work).

```csharp
// Host.Api or Host.Worker: the same declaration, a different composition
builder.AddModules(m => m
    .Core<UsersModuleDefinition>((s, cfg) => s.AddUsersServices(cfg))
    .Module<BlogsModuleDefinition>((s, cfg) => s.AddBlogsServices(cfg), c => c.AddBlogsConsumers())
    .Module<PostsModuleDefinition>((s, cfg) => s.AddPostsServices(cfg), c => c.AddPostsConsumers()));
```

```json
{
  "Modules": {
    "Blogs": { "Enabled": true },
    "Posts": { "Enabled": true, "PageSize": 20, "Schedules": { "PurgeDrafts": "0 4 * * *" } }
  }
}
```

- `Schedules:<CommandName>` overrides the cron expression a module passed to `Schedule<T>`.
- `UseModuleSchemas()` (end of `OnModelCreating`) gives each entity the schema of the first
  namespace segment below the namespace of the `DbContext` (`Models.UserGroups.Group` goes to
  `user_groups`). An owned type goes with its owner, a schema set with `ToTable(name, schema)` is
  kept, and the entities of an assembly without a `DbContext` are left alone.
- `SaveVersionedAsync(entity, version)` saves on an entity with a `uint Version` property configured
  with `IsRowVersion()` (`xmin` on PostgreSQL). It returns a `concurrency_conflict` error, and saves
  nothing, when the entity changed since the caller read `version`.

The host provides what the package does not: the `DbContext` (and its migrations), the messaging and
scheduling libraries that read the `MessageHandlerRegistration` and `ScheduleRegistration`
singletons, and the implementations of the other contracts (`IMessageBus`, `ICacheService`...).

### MGremy.Platform.AspNetCore

| Namespace                                  | Content                                                                                       |
| ------------------------------------------ | --------------------------------------------------------------------------------------------- |
| `MGremy.Platform.AspNetCore.Modules`       | `AddModules` and `UseModules`, `ModuleEndpointRouteBuilder`, `Core` / `Module` with endpoints |
| `MGremy.Platform.AspNetCore.Authorization` | `ICurrentUser`, `RequirePermission`                                                           |
| `MGremy.Platform.AspNetCore.Errors`        | `ServiceErrorResponse.ToProblem()`                                                            |

- `AddModules` of a `WebApplicationBuilder` adds what the endpoints share: permissions, validation,
  problem details (JSON whatever the `Accept` header, with `traceId`), API versions (header
  `X-Api-Version` or query `api-version`, default `1.0`), a 409 for a `DbUpdateConcurrencyException`
  and one OpenAPI document per active module, named after its id.
- `UseModules()` handles errors, authenticates and authorizes, then maps `GET /modules` (the active
  ids, for any authenticated user) and each active module below `/{id}`. Module endpoints require an
  authenticated user unless they allow anonymous callers. A 500 says nothing of the exception.
- `RequirePermission("blogs:write")` answers 401 to an anonymous caller and 403 to a user who is
  unknown to the application or lacks the permission (`*` grants all). The host refuses to start
  when an endpoint requires a permission no declared module defines, or when `UseModules` was not
  called.
- Endpoints taking a request that has a FluentValidation validator (registered, or found in the
  assembly of the endpoint) are validated: a 400 `validation_failed` with `errors` made of a JSON
  `pointer`, a stable `code` and the `params` of the rule, never the messages or the submitted
  values.
- Every module endpoint declares its API version (`.HasApiVersion(1.0)`): an endpoint without one
  answers 400 `UnsupportedApiVersion` even to the default version.

```csharp
builder.Services.AddScoped<ICurrentUser, CurrentUser>();   // loads the user and the permissions of the request
builder.AddModules(m => m
    .Core<UsersModuleDefinition>((s, cfg) => s.AddUsersServices(cfg), e => e.MapUsersEndpoints())
    .Module<BlogsModuleDefinition>((s, cfg) => s.AddBlogsServices(cfg),
        e => e.MapBlogsEndpoints(withPosts: e.IsActive(PostsModule.Id))));

var app = builder.Build();
app.UseModules();
app.MapOpenApi();                                          // serves the documents, development only for instance
```

The host provides the authentication (the default scheme), `ICurrentUser`, the middlewares that must
run before the authentication (forwarded headers) and the route that serves the OpenAPI documents.

### MGremy.Platform.Caching

The host calls `services.AddRedisCaching(connectionString)` once. A module calls
`services.AddModuleCache()` in its own registration and injects
`[FromKeyedServices(BlogsModule.Id)] ICacheService`: its keys and tags are prefixed with its id, so
two modules never share an entry. Entries live five minutes by default.

### MGremy.Platform.Storage

`services.AddLocalFileStorage(dataPath)` registers `IFileStorageService` on a folder of the disk. A
name resolving outside the folder is refused with an `ArgumentException`. Symbolic links inside the
folder are followed: only the application writes there.

### MGremy.Platform.Realtime.Redis

`services.AddRedisRealtimeSignal(connectionString)` registers `IRealtimeSignal` on Redis
publish/subscribe. Nothing is stored: an instance that is not subscribed misses the signal. The
callbacks of a subscription run one after the other, and one that throws is logged.

### MGremy.Platform.Scheduling.Quartz

`services.AddQuartzScheduling<AppDbContext>(connectionString)` runs the schedules the modules
declare with `Schedule<TCommand>(cron)`. A job has no logic: it sends its command as
`SystemActor("blogs.purge-drafts")` and saves the context, which releases the command. The jobs are
stored in PostgreSQL: one Worker runs each of them, and a run missed while every Worker was down is
caught up once. At startup, the jobs of the modules no longer active are deleted.

- The cron has five fields, in UTC. Restricting both the day of the month and the day of the week is
  refused: Quartz cannot express it.
- The package never creates its tables: copy `quartz-postgresql.sql` (folder `sql` of the package)
  into a migration of the application. It creates them in the `quartz` schema, and a Worker refuses
  to start without them. A Quartz upgrade that changes the tables needs a new migration.

### MGremy.Platform.Messaging.Brighter

`IMessageBus` and the consumers of the modules, on
[Brighter](https://github.com/BrighterCommand/Brighter) with its PostgreSQL outbox and RabbitMQ. The
modules never see Brighter.

| Method                                                 | Host                                                     |
| ------------------------------------------------------ | -------------------------------------------------------- |
| `AddMessageBus<TDbContext>()`                          | Only publishes (an API): no connection to the broker     |
| `AddBrighterMessaging<TDbContext>(database, rabbitMq)` | A Worker: sends the outbox and runs the consumers        |
| `AddInMemoryMessaging<TDbContext>(database)`           | Application tests: same outbox and inbox, without broker |

- **Publishing**: the messages are written to the outbox by `SaveChangesAsync`, in the transaction
  of the data. Without a save, nothing is sent. `SaveChanges` (synchronous) throws when messages
  wait.
- **Handling**: the inbox row, the work of the handler and its messages are in one transaction, so a
  handler must not open its own. A failure is tried again 3 times, 2 seconds apart, then goes to
  `{queue}.errors`. `Modules:<Id>:Consumers:<Message>:Parallelism` sets the consumers of a queue (1
  by default).
- **Disabled module**: at startup the Worker deletes its empty queues, and unbinds those still
  holding messages (warning and `Degraded` health check) until the module is active again.
- **Tables**: copy `messaging-postgresql.sql` (folder `sql` of the package) into a migration.

Limits:

- `EnableRetryOnFailure` is refused at startup: EF Core does not let an interceptor open a
  transaction under a retrying strategy.
- No ordering: Brighter sends the newest messages first.
- A message without any bound queue is dropped by the broker: a subscriber only gets what is sent
  once its queue exists.
- A foreign message with invalid AMQP properties blocks its queue: Brighter cannot reject it. Remove
  it by hand, and let only the application write to its exchanges.
- The Workers sharing a database must have the same active modules.
- A duplicate received more than 30 days after the message was handled is handled again: the inbox
  forgets it.

Brighter 10.8.2 needs workarounds, each explained where it is (`SweeperLock`, `OriginTracer`,
`RabbitMqProducer`, `RabbitMqChannel`, `ProducerRegistry`, `MessagingOutbox`, `MessageProcessor`).
Check them again at each upgrade.

## Adding a package

1. Create `packages/dotnet/MGremy.<Name>/MGremy.<Name>.csproj` with only its `PackageId`,
   `Description` and `PackageTags` (everything else comes from `Directory.Build.props`).
2. Create `packages/dotnet/tests/MGremy.<Name>.Tests/MGremy.<Name>.Tests.csproj` referencing it,
   with `Conventions/TestConvention.Unit.cs`.
3. Add both to `MGremy.slnx` (folders `/Packages/` and `/Tests/`), and any new NuGet version to
   `Directory.Packages.props`.
4. To publish it, add a `project.json` like the one of `MGremy.Specifications` (release
   configuration) and its name to `release.projects` (`nx.json`) and to the `pack` step of
   `publish.yml`.
5. `dotnet restore MGremy.slnx`, then `pnpm exec nx run-many -t build test pack -p 'MGremy.*'`.

## Pitfalls

- A target failing with `NETSDK1004` (assets file not found) means the restore was not run: run
  `dotnet restore MGremy.slnx`.
- A `.csproj` outside `packages/dotnet` (or `apps/sandbox-back`) is not an Nx project: widen the
  `include` of the plugin in `nx.json`.
- A `PackageReference` with a `Version` fails the restore (central package management).
