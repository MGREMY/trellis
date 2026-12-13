# Data

> **Read this when** you touch the EF Core packages: the pending migrations check or the concurrency
> conflicts.

The platform does not own the database: the application chooses its provider, its `DbContext` and
its migrations. Two small packages cover what every host using EF Core needs. Both depend on
`Microsoft.EntityFrameworkCore.Relational` only, never on a provider: they work on any relational
database EF Core supports.

The messaging stores its outbox and its inbox in the `DbContext` of the application with a third
package ([messaging](messaging.md#storage)).

## Pending migrations

`MGremy.Platform.EntityFrameworkCore` refuses to start a host whose database is not up to date,
instead of failing on the first query that reaches a missing column.

```csharp
builder.Services.AddPendingMigrationsCheck<AppDbContext>();
```

- It is an `IStartupCheck` ([startup checks](platform.md#startup-checks)): the problems list every
  pending migration.
- Called by the hosts using the database (the API, the Worker), never by the one applying the
  migrations, which could not start to apply them.
- The EF Core tools build the host without starting it: `dotnet ef` is not blocked.
- A context that is not registered, because its module is disabled, or that is not relational (the
  in-memory provider) is not checked.

## Concurrency conflicts

`MGremy.Platform.AspNetCore.EntityFrameworkCore` answers 409 when a `DbUpdateConcurrencyException`
goes through a service, instead of a 500: two users changed the same row, the second one must reload
it.

```csharp
builder.Services.AddConcurrencyConflictHandler();
```

The problem has the code `concurrency_conflict` ([problems](aspnetcore.md#problems)). Any other
exception is left to the other handlers, then to the default 500 without details. A service that can
resolve the conflict itself (retry, merge) catches the exception and never reaches the handler.

## Pitfalls

- The concurrency handler needs `UseModules` (its exception handler) and an `ICurrentUser`, like
  every request of an API ([aspnetcore](aspnetcore.md#pitfalls)).
- The migrations check runs at every start: a host started before the migrations are applied refuses
  to start, by design. Apply the migrations first (a migrator, a deployment step).
