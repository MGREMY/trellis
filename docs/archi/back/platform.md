# Platform

> **Read this when** you touch `AddModules`, `IModuleBuilder`, the startup checks, the actors or the
> use case contracts (`IServiceAsync`, `ServiceResponse`).

`MGremy.Platform.Abstractions` holds the contracts a module sees; `MGremy.Platform` composes the
modules in a host. The concept of module, its id and its activation are described in
[modules](../common/modules.md); this page is how the back implements it.

## MGremy.Platform.Abstractions

The contracts, with no logic and no dependency: no ASP.NET Core, no EF Core, no engine. One folder
per concern, the folder being the namespace:

| Namespace                               | Content                                                                                   |
| --------------------------------------- | ----------------------------------------------------------------------------------------- |
| `MGremy.Platform.Abstractions`          | `PlatformConstants.Errors`: the error codes common to every module                        |
| `MGremy.Platform.Abstractions.Modules`  | `IModuleDefinition`, `IModuleBuilder`, `IModuleState`, `ModuleStatus`, `IOptionalService` |
| `MGremy.Platform.Abstractions.Services` | `IServiceAsync<TQuery>`, `IServiceAsync<TQuery, TResult>`, `ServiceResponse`, the errors  |
| `MGremy.Platform.Abstractions.Actors`   | `Actor` (`UserActor`, `SystemActor`, `AnonymousActor`), `ICurrentActor`, `ActorContext`   |
| `MGremy.Platform.Abstractions.Startup`  | `IStartupCheck`, `AddStartupCheck<T>()`                                                   |

## Composing the modules

`AddModules` (on an `IHostApplicationBuilder`) is the only entry point, called once with every
module of the host. `MGremy.Platform.AspNetCore` has its own `AddModules` on a
`WebApplicationBuilder`, which calls this one and adds the HTTP side ([aspnetcore](aspnetcore.md)).

```csharp
// A Worker: no HTTP, the same modules as the API
var builder = Host.CreateApplicationBuilder(args);
builder.AddModules(m => m
    .Core<UsersModuleDefinition>(users => users.AddUsers())
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs())
    .Remote<BillingModuleDefinition>(services => services.AddBillingClient()));
```

`AddUsers()` and `AddBlogs()` are the registrations of the modules, in their `X.Services`: each says
what its module uses ([a back module](../common/modules.md#a-back-module)).

`AddModules` runs in this order:

1. Reads the status of every declared module (`Modules:<Section>:Enabled`) and checks the
   definitions: ids, sections, `Requires`, `Optional`, permissions.
2. Registers what every host needs: `IModuleState`, `IOptionalService`, the scoped `ActorContext` as
   `ICurrentActor`, and the hosted service that runs the startup checks, first of all.
3. Runs the registration of each active module with its `IModuleBuilder`: its id, the service
   collection and its own configuration section.
4. Throws one `PlatformStartupException` with every problem of steps 1 and 3.

A module registers its services and what the packages add to it through `IModuleBuilder`
(`AddCache`, `AddStorage`, `AddConsumers`, `AddSchedules`, see [domains](domains.md)). A package
adds a method to it with an `extension(IModuleBuilder module)` block in its `*.Abstractions`.

- `IModuleState` gives the status of any module (`Disabled`, `Local`, `Remote`) and the active
  definitions.
- `IOptionalService.TryGet<T>(out service)` gives the service of an optional module, or nothing when
  the module is not active: a disabled module registers nothing, so its contracts resolve to
  nothing.
- A `Remote` module only registers the client the host gives it: the module runs in another process.

## Startup checks

A wrong setting must stop the start, with every problem at once, rather than fail at the first
request. Where a check goes depends on what it needs:

| What the check needs                                       | Where it goes                                                                               |
| ---------------------------------------------------------- | ------------------------------------------------------------------------------------------- |
| a value of an option                                       | `Validate` and `ValidateOnStart` on the options                                             |
| only what one `AddX` declares                              | the end of that `AddX`: it throws `PlatformStartupException` or `InvalidOperationException` |
| what several registrations declare, or an outside resource | an `IStartupCheck`                                                                          |
| a setting of a module, read while it registers             | `IModuleBuilder.ReportProblem`                                                              |

An `IStartupCheck` returns its problems, one sentence each saying how to fix it. It is added with
`services.AddStartupCheck<TCheck>()`: adding it twice runs it once, so each module using a package
can add the check of that package. The checks run once, from a scope (they can inject a
`DbContext`), when the host starts and before any other hosted service; the host refuses to start
with the problems of all of them.

A check blocks the start: a resource that may be briefly unavailable belongs in a health check.

## Use cases

A use case implements `IServiceAsync<TQuery>` or `IServiceAsync<TQuery, TResult>` and returns a
`ServiceResponse`: a C# union of the success (`ServiceSuccessResponse`, or the value) and a
`ServiceErrorResponse`. The error is itself a union of `NotFoundError`, `ConflictError`,
`ForbiddenError` and `InvalidError`, each with a stable code and its parameters
([errors](../common/modules.md#errors)). The values and the errors convert implicitly:

```csharp
internal sealed class GetBlogTitle : IGetBlogTitle   // IServiceAsync<Guid, string>
{
    private readonly AppDbContext _db;

    public GetBlogTitle(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<string>> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Blogs.Where(x => x.Id == id).Select(x => x.Title).FirstOrDefaultAsync(ct) is { } title
            ? title
            : ServiceErrorResponse.NotFound(BlogsErrors.NotFound, new Dictionary<string, object?> { ["id"] = id });
    }
}
```

The caller consumes it with an exhaustive `switch`; over HTTP, `ToProblem()` turns the error into a
problem ([aspnetcore](aspnetcore.md)).

## Actors

`ICurrentActor` gives the `Actor` of the action being run ([actors](../common/modules.md#actors)):

- `AddModules` registers the scoped `ActorContext` as `ICurrentActor`: `AnonymousActor` until the
  code starting the action calls `Set`, such as a scheduled task setting a `SystemActor`.
- `MGremy.Platform.AspNetCore` replaces it with the user of the request, read from `ICurrentUser`.
- The messaging sets the actor of the published message in the scope of its handler
  ([messaging](messaging.md)).

## Pitfalls

- `AddModules` twice throws: one call declares every module of the host.
- A module listed in `Requires` must be active: disable the module that requires it, or enable both.
- A check of a module that is disabled never runs: the module never registered it.
- `IOptionalService` and `IModuleState` tell whether a module is active, not whether it answers: a
  `Remote` module may be down.
