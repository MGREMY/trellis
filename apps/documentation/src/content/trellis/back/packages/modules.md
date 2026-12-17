---
name: Modules
order: 1
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/MGremy.Platform'
---

# Modules

A module is a feature with an id. **MGremy.Platform.Abstractions** holds what a module declares and
uses, **MGremy.Platform** composes the modules in a host.

## Declaring a module

The id starts everything the module names: permissions, error codes, messages, cache keys.

```csharp
public static class BlogsModule
{
    public const string Id = "blogs";
}

public static class BlogsPermissions
{
    public const string Read = "blogs:read";
    public const string Write = "blogs:write";
}
```

```csharp
using MGremy.Platform.Abstractions.Modules;

public sealed class BlogsModuleDefinition : IModuleDefinition
{
    public string Id => BlogsModule.Id;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => ["posts"];
    public IReadOnlyList<string> Permissions => [BlogsPermissions.Read, BlogsPermissions.Write];
}
```

| Property      | Content                                                                                                  |
| ------------- | -------------------------------------------------------------------------------------------------------- |
| `Id`          | Lowercase kebab-case, starting with a letter: `blogs`, `blog-posts`. `modules` and `health` are reserved |
| `Requires`    | Modules that must be active for this one to start                                                        |
| `Optional`    | Modules this one uses when they are active                                                               |
| `Permissions` | Keys of the form `blogs:write`: the id, `:`, the action                                                  |

## Registering its services

The registration of a module is a method on `IModuleBuilder`. It adds its services, and what the
platform packages give it.

```csharp
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using MGremy.Platform.Storage.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;

public static class BlogsRegistration
{
    extension(IModuleBuilder blogs)
    {
        public IModuleBuilder AddBlogs()
        {
            blogs.Services.AddScoped<IGetBlog, GetBlog>();
            blogs.Services.AddScoped<ICreateBlog, CreateBlog>();
            blogs.Services.AddScoped<IArchiveBlog, ArchiveBlog>();

            return blogs
                .AddCache()
                .AddStorage()
                .AddConsumers(c => c
                    .Handle<RebuildSearchIndex, RebuildSearchIndexHandler>(BlogsModule.Id))
                .AddSchedules(s => s.Run<NightlyCleanup>("0 3 * * *"));
        }
    }
}
```

| Member of `IModuleBuilder` | Gives                                                       |
| -------------------------- | ----------------------------------------------------------- |
| `ModuleId`                 | The id of the module                                        |
| `Services`                 | The service collection of the host                          |
| `Configuration`            | The section of the module only, `Modules:Blogs` for `blogs` |
| `ReportProblem(problem)`   | Reports a wrong setting: the host refuses to start          |

What a module can add, each from the `Abstractions` of its domain:

| Method              | Adds                                   | Page                                            |
| ------------------- | -------------------------------------- | ----------------------------------------------- |
| `AddCache()`        | Its own cache                          | [Caching](/trellis/back/packages/caching)       |
| `AddStorage(name)`  | Its own files in a storage of the host | [Storage](/trellis/back/packages/storage)       |
| `AddSchedules(...)` | Tasks run on a cron                    | [Scheduling](/trellis/back/packages/scheduling) |
| `AddConsumers(...)` | Handlers of messages                   | [Messaging](/trellis/back/packages/messaging)   |

You add your own the same way, with an extension on `IModuleBuilder`:

```csharp
public static class AuditExtensions
{
    extension(IModuleBuilder module)
    {
        public IModuleBuilder AddAudit()
        {
            module.Services.AddSingleton(new AuditedModule(module.ModuleId));

            return module;
        }
    }
}

public sealed record AuditedModule(string Id);
```

## Composing a host

`AddModules` declares every module of the host, in one call. The order does not matter.

```csharp
using MGremy.Platform.Modules.Extensions;

using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.AddModules(m => m
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs())
    .Module<PostsModuleDefinition>(posts => posts.AddPosts()));

builder.Build().Run();
```

`AddBlogs` also needs the engines of what it uses, such as `AddCaching`: see the page of each
domain. In an API, use the `AddModules` of **MGremy.Platform.AspNetCore** instead
([HTTP](/trellis/back/packages/http)).

A host declares a module in one of three ways:

```csharp
modules
    .Core<UsersModuleDefinition>(users => users.AddUsers())
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs())
    .Remote<BillingModuleDefinition>((services, configuration) =>
        services.AddSingleton<IGetInvoice>(new GetInvoiceClient(configuration["Url"]!)));
```

| Method   | Active when         | Runs                                                                           |
| -------- | ------------------- | ------------------------------------------------------------------------------ |
| `Core`   | Always              | In this process                                                                |
| `Module` | `Enabled` is `true` | In this process                                                                |
| `Remote` | `Enabled` is `true` | In another process: the host only registers a client implementing its services |

## Activation

```json
{
  "Modules": {
    "Blogs": { "Enabled": true },
    "Posts": { "Enabled": false }
  }
}
```

The section is the id in PascalCase: `blog-posts` reads `Modules:BlogPosts`. Two ids with the same
section (`blog-posts` and `blogposts`) are refused. `Enabled` is `true` or `false`; a missing value
means disabled.

The registration of a disabled module never runs: it has no service, route, handler or schedule.

## Dependencies

Every module listed in `Requires` or `Optional` must be declared in the host, even when it is
disabled. A module listed in `Requires` must also be active, or the host refuses to start.

A module calls another one through the interfaces of its services. When the other module is
optional, ask `IOptionalService`:

```csharp
public sealed class BlogSummary
{
    private readonly IOptionalService _optional;

    public BlogSummary(IOptionalService optional)
    {
        _optional = optional;
    }

    public async Task<int?> CountPostsAsync(Guid blogId, CancellationToken ct)
    {
        if (!_optional.TryGet<ICountPosts>(out var countPosts)) return null;

        return await countPosts.ExecuteAsync(blogId, ct) switch
        {
            int count => count,
            ServiceErrorResponse => null,
        };
    }
}
```

`IModuleState`, a singleton, tells which modules are active:

| Member          | Gives                                                         |
| --------------- | ------------------------------------------------------------- |
| `ActiveModules` | The definitions of the active modules                         |
| `GetStatus(id)` | `Disabled`, `Local` or `Remote`; `Disabled` for an unknown id |
| `IsActive(id)`  | `true` when the module is local or remote                     |

Both tell that a module is active, not that a remote one answers.

## Use cases

A use case implements `IServiceAsync<TQuery>`, or `IServiceAsync<TQuery, TResult>` when it returns a
value. These interfaces are only a convention: nothing registers them for you.

```csharp
using MGremy.Platform.Abstractions.Services;

public sealed record BlogModel(Guid Id, string Title);
public sealed record CreateBlogQuery(string Title);

public interface IGetBlog : IServiceAsync<Guid, BlogModel>;
public interface ICreateBlog : IServiceAsync<CreateBlogQuery, Guid>;
public interface IArchiveBlog : IServiceAsync<Guid>;
```

The result is a `ServiceResponse`, a union of the success and a `ServiceErrorResponse`. A value or
an error converts to it:

```csharp
internal sealed class CreateBlog : ICreateBlog
{
    private readonly AppDbContext _db;

    public CreateBlog(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<Guid>> ExecuteAsync(
        CreateBlogQuery query,
        CancellationToken ct = default)
    {
        if (await _db.Blogs.AnyAsync(x => x.Title == query.Title, ct))
            return ServiceErrorResponse.Conflict(
                BlogsErrors.TitleTaken,
                new Dictionary<string, object?> { ["title"] = query.Title });

        var blog = new Blog { Id = Guid.CreateVersion7(), Title = query.Title };
        _db.Blogs.Add(blog);
        await _db.SaveChangesAsync(ct);

        return blog.Id;
    }
}
```

| Error            | Created with                                   | Over HTTP |
| ---------------- | ---------------------------------------------- | --------- |
| `NotFoundError`  | `ServiceErrorResponse.NotFound(code, params)`  | 404       |
| `ConflictError`  | `ServiceErrorResponse.Conflict(code, params)`  | 409       |
| `ForbiddenError` | `ServiceErrorResponse.Forbidden(code, params)` | 403       |
| `InvalidError`   | `ServiceErrorResponse.Invalid(code, params)`   | 400       |

`params` is optional. The code is stable and never translated; prefix it with the id of the module:

```csharp
public static class BlogsErrors
{
    public const string NotFound = "blogs.not_found";
    public const string TitleTaken = "blogs.title_taken";
}
```

The caller reads the result with a `switch`:

```csharp
var message = await getBlog.ExecuteAsync(id, ct) switch
{
    BlogModel blog => blog.Title,
    ServiceErrorResponse error => error switch
    {
        NotFoundError e => e.Code,
        ConflictError e => e.Code,
        ForbiddenError e => e.Code,
        InvalidError e => e.Code,
    },
};
```

A use case that returns no value ends with `return new ServiceSuccessResponse();`.

## Actors

`ICurrentActor` tells who started the current action:

```csharp
using MGremy.Platform.Abstractions.Actors;

public sealed class BlogAudit
{
    private readonly ICurrentActor _currentActor;

    public BlogAudit(ICurrentActor currentActor)
    {
        _currentActor = currentActor;
    }

    public async Task<string> DescribeAsync(CancellationToken ct)
    {
        return await _currentActor.GetAsync(ct) switch
        {
            UserActor user => $"user {user.UserId}",
            SystemActor system => $"system {system.Name}",
            AnonymousActor => "anonymous",
        };
    }
}
```

| Where the code runs | Actor                                                                  |
| ------------------- | ---------------------------------------------------------------------- |
| Request of an API   | `UserActor` when the application knows the user, else `AnonymousActor` |
| Scheduled task      | `SystemActor`, named after the task                                    |
| Message handler     | The actor who published the message                                    |
| Anywhere else       | `AnonymousActor`, until the code sets one                              |

In a host without HTTP, code that starts an action by itself sets its actor on the `ActorContext` of
the scope:

```csharp
await using var scope = scopes.CreateAsyncScope();
scope.ServiceProvider.GetRequiredService<ActorContext>().Set(new SystemActor("import"));
```

Scheduled tasks and message handlers are made to run in a Worker. They can also run in an API, but
they lose their actor there: `ICurrentActor` reads the user of the request, and without a request it
is always `AnonymousActor`.

## Startup checks

A wrong setting stops the start instead of failing at the first request. `AddModules` throws a
`PlatformStartupException` listing every problem of the definitions and of their activation:

```text
The application cannot start:
- The module 'blogs' lists 'posts' in Optional, which is not a declared module.
```

A module adds its own problems while it registers:

```csharp
if (blogs.Configuration["ImportUrl"] is { } url && !Uri.TryCreate(url, UriKind.Absolute, out _))
    blogs.ReportProblem($"'Modules:Blogs:ImportUrl' is '{url}': it must be an address.");
```

An `IStartupCheck` is for what needs the finished registrations, or an outside resource. It returns
one sentence for each problem:

```csharp
using MGremy.Platform.Abstractions.Startup;

internal sealed class DefaultBlogCheck : IStartupCheck
{
    private readonly AppDbContext _db;

    public DefaultBlogCheck(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct)
    {
        return await _db.Blogs.AnyAsync(ct)
            ? []
            : ["There is no blog in the database: run the seed."];
    }
}
```

```csharp
blogs.Services.AddStartupCheck<DefaultBlogCheck>();
```

- The checks run when the host starts, before the hosted services, in a scope: they can inject a
  `DbContext`.
- The problems of all the checks are listed together. A check that throws stops the start at once.
- Adding the same check twice runs it once.
- A check blocks the start: a resource that may be briefly down belongs in a health check.
