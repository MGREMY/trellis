---
name: Entity Framework Core
order: 3
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/MGremy.Platform.EntityFrameworkCore'
---

# Entity Framework Core

Two small packages for the hosts using EF Core: one refuses to start on an outdated database, the
other turns a concurrency conflict into a 409. Your application keeps its `DbContext`, its provider
and its migrations; both packages only depend on `Microsoft.EntityFrameworkCore.Relational`.

```csharp
using MGremy.Platform.AspNetCore.EntityFrameworkCore.Extensions;
using MGremy.Platform.EntityFrameworkCore.Extensions;

builder.Services.AddPendingMigrationsCheck<AppDbContext>();
builder.Services.AddConcurrencyConflictHandler();
```

## Pending migrations

`AddPendingMigrationsCheck<TDbContext>()`, from **MGremy.Platform.EntityFrameworkCore**, is a
[startup check](/trellis/back/packages/modules#startup-checks): it needs `AddModules`. The host does
not start while a migration is missing, and lists each of them:

```text
The application cannot start:
- The migration '20261217143222_Initial' of AppDbContext is not applied to the database.
```

- Call it in the hosts that use the database, never in the one that applies the migrations: it could
  not start.
- `dotnet ef` still works: it builds the host without starting it.
- A context that is not registered, or not relational, is not checked.
- It only knows the migrations EF Core finds. When they are in another assembly than the context,
  set `MigrationsAssembly` in the options of the provider.

In a generated application, a separate host applies them: see
[database](/trellis/back/application/database).

## Concurrency conflicts

`AddConcurrencyConflictHandler()`, from **MGremy.Platform.AspNetCore.EntityFrameworkCore**, answers
409 when a `DbUpdateConcurrencyException` goes through a route: someone else changed the row since
it was read. Without it, the answer is a 500.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "code": "concurrency_conflict",
  "params": null,
  "traceId": "00-728c5ecf82ebb2ac34a746813d1919f2-d4d93fa6dfc79e7a-02"
}
```

EF Core only throws this exception for an entity with a concurrency token. With PostgreSQL:

```csharp
// In the entity: PostgreSQL changes this value at each update
[Timestamp]
public uint Version { get; set; }
```

The handler runs in the exception handler added by `UseModules`
([HTTP](/trellis/back/packages/http)). Other exceptions are left to the other handlers. A use case
that can solve the conflict itself catches the exception.
