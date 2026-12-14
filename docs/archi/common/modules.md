# Modules

> **Read this when** you add or change a module, its id, its permissions or its error codes, or
> anything that decides whether a module is active, on the back or on the front.

An application built on these packages is a set of modules. A module is a feature with an id: the
same module exists on the back (`MGremy.Platform`) and on the front (`@mgremy/core/modules`), under
the same id. The back decides which modules are active; the front asks it and follows.

The hosts only compose the modules: an API and a Worker declare the same modules, and each runs the
part it can (endpoints for the one, consumers and schedules for the other).

| Concept      | Back                                                  | Front                                          |
| ------------ | ----------------------------------------------------- | ---------------------------------------------- |
| Declaration  | `IModuleDefinition`, declared with `AddModules`       | `AppModule`, declared with `provideAppModules` |
| Activation   | `Modules:<Section>:Enabled`, checked at startup       | `GET /api/modules`, once the user is known     |
| Dependencies | `Requires`, `Optional`                                | `requires`, `optional`                         |
| Access       | `RequirePermission("<id>:<action>")` on the endpoints | `requirement` of the module and of its entries |
| Routes       | `/{id}/...`                                           | `/{id}/...`                                    |

## Identity

- The id is lowercase kebab-case, starting with a letter: `^[a-z][a-z0-9-]*\z` (`blogs`,
  `blog-posts`). `modules` and `health` are reserved: they are routes of the platform and of the
  host.
- The configuration section is the id in PascalCase, under `Modules`: `blog-posts` reads
  `Modules:BlogPosts`. Two ids giving the same section (`blog-posts` and `blogposts`) are refused.
- Everything a module names starts with its id, so two modules never collide:

| What                   | Name                             | Example                        |
| ---------------------- | -------------------------------- | ------------------------------ |
| Routes                 | `/{id}/...`                      | `/blogs/{id}`                  |
| OpenAPI document       | the id                           | `blogs`                        |
| Permission             | `{id}:{action}`                  | `blogs:write`                  |
| Error code             | `{id}.{code}`                    | `blogs.slug_taken`             |
| Message                | `{id}.{message in kebab-case}`   | `blogs.blog-archived`          |
| Queue of a handler     | `{handler id}.on.{message name}` | `posts.on.blogs.blog-archived` |
| Scheduled task         | `{id}.{task in kebab-case}`      | `blogs.nightly-cleanup`        |
| Cache keys, file names | prefixed with the id             | `blogs:...`, `blogs/...`       |
| Translations (front)   | prefixed with the id             | `blogs.title`                  |

## Activation

A module is declared in one of three ways:

| Kind     | Active when                         | Runs                                                     |
| -------- | ----------------------------------- | -------------------------------------------------------- |
| `Core`   | always                              | in this process                                          |
| `Module` | `Modules:<Section>:Enabled` is true | in this process                                          |
| `Remote` | `Modules:<Section>:Enabled` is true | in another process, reached through a client of the host |

`Enabled` is `true` or `false`; missing means disabled. A disabled module is absent, not hidden: its
registration never runs, so it has no service, endpoint, handler, schedule, cache or storage, and
its implementation assembly is never loaded.

- `Requires` lists the modules it cannot work without: the host refuses to start when one of them is
  not active. `Optional` lists the modules it uses when they are active (`IOptionalService`,
  `IModuleState.IsActive`, `ModuleEndpointRouteBuilder.IsActive`).
- Every module listed must be declared. A core module may be listed, to document the dependency: it
  is always active, so `IsActive` and `TryGet` always find it.
- The order of declaration is free. Each module only receives its own configuration section.

The front declares the modules of its build. A module is active on the front when it is declared,
enabled on the back (`GET /api/modules` by default) and every module it requires is active. An
anonymous user has no active module, and the route of an inactive module does not match (404).
Details: [front modules](../front/modules.md).

## Calling another module

A module asks another one for data by calling its services, never by reading its tables. The
interfaces of the services are in the `X.Abstractions` of the module, which every module may
reference; the implementation stays in its `X.Services`.

| The other module is | The caller                                                                        |
| ------------------- | --------------------------------------------------------------------------------- |
| in `Requires`       | injects the interface: the module is always active when the caller is             |
| in `Optional`       | asks `IOptionalService.TryGet<T>(out var service)`, and does without it otherwise |
| `Remote`            | injects the same interface, implemented by the client the host registers          |

The call returns a `ServiceResponse`, like any use case ([platform](../back/platform.md#use-cases)).
A local call runs in the scope and the transaction of the caller, as the same actor. To tell other
modules that something happened, or to have one of them do something later, use the messaging
instead ([messaging](../back/messaging.md)).

## Startup checks

The host refuses to start while something is wrong, and lists every problem at once in a
`PlatformStartupException`, one sentence each saying how to fix it:

- At `AddModules`: the ids, the sections, `Requires` and `Optional`, the permissions, `Enabled`,
  then the problems the modules report while registering (`IModuleBuilder.ReportProblem`).
- When the host starts, before any hosted service: the `IStartupCheck` of the modules and of the
  packages, such as a cron that is not valid or a storage a module uses that the host does not
  define.

A wrong setting never reaches production as a runtime error: it stops the start.

## Permissions

- A module defines its permissions in `IModuleDefinition.Permissions`, each `{id}:{action}`.
- An endpoint requiring a permission no active module defines makes the host refuse to start.
- `RequirePermission` answers 401 to an anonymous caller, and 403 to a user unknown to the
  application or lacking the permission. `*` grants every permission.
- The application loads the user and its permissions (`ICurrentUser`): the packages never decide who
  has what.

## Errors

The API is not localized: an error is a stable code with parameters, and the front translates it.

- The codes common to every module have no prefix (`PlatformConstants.Errors`: `not_found`,
  `validation_failed`, `concurrency_conflict`, the validation rules such as `max_length`).
- The codes of a module are prefixed with its id (`blogs.slug_taken`).
- A use case returns a `ServiceResponse`: a value, or a `NotFound`, `Conflict`, `Forbidden` or
  `Invalid` error with its code and its parameters. The HTTP layer turns it into a problem with the
  matching status, `code` and `params`.

## Actors

Every action knows who started it: an `Actor` is a `UserActor`, a `SystemActor` (a scheduled task,
named after it) or an `AnonymousActor`. A use case reads it from `ICurrentActor`, whatever started
it:

- in an API, the user of the request;
- in a Worker, the actor set by the code starting the action (`ActorContext`);
- in a message handler, the actor of the action that published the message, through every message it
  publishes in turn.

## A back module

The module says what it uses, in its own registration; the host only says which modules it runs.
`X.Services` exposes an extension on `IModuleBuilder`, and each package adds its own methods to it:

```csharp
// Blogs.Services: everything the module needs
public static class Extensions
{
    extension(IModuleBuilder blogs)
    {
        public IModuleBuilder AddBlogs()
        {
            blogs.Services.AddScoped<IGetBlogTitle, GetBlogTitle>();

            return blogs
                .AddCache()
                .AddStorage()
                .AddConsumers(c => c.Handle<UserDeleted, UserDeletedHandler>(UsersModule.Id))
                .AddSchedules(s => s.Run<NightlyCleanup>("0 3 * * *"));
        }
    }
}

// Host: the modules it runs, and their endpoints in an API
builder.AddModules(m => m
    .Core<UsersModuleDefinition>(users => users.AddUsers(), e => e.MapUsers())
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs(), e => e.MapBlogs()));
```

The host passes the registration because it cannot find it alone: the definition is in
`X.Abstractions`, which the other modules see and which cannot reference `X.Services`, and the
packages use no reflection.

```json
{
  "Modules": {
    "Blogs": { "Enabled": true, "Schedules": { "NightlyCleanup": "0 4 * * *" } },
    "Posts": { "Enabled": false }
  }
}
```

A module is split in projects so that the other modules only see its contracts, as in the
`MGremy.Platform.TestModules.Samples.*` fixture of the tests:

| Project          | Content                                                                 | Seen by        |
| ---------------- | ----------------------------------------------------------------------- | -------------- |
| `X.Contracts`    | id, permissions, error codes, messages                                  | every module   |
| `X.Abstractions` | definition of the module, interfaces of its services                    | every module   |
| `X.Services`     | use cases, message handlers, scheduled tasks, the registration `AddX()` | the hosts only |
| `X.Endpoints`    | HTTP contracts and routes (`MapX()`)                                    | the API only   |

The handlers and the scheduled tasks are with the use cases: the module declares them in every host,
and only the host able to run them does ([domains](../back/domains.md#rules)).

What each package adds to a module: [platform](../back/platform.md), [domains](../back/domains.md).
The front side of a module: [a front module](../front/modules.md#a-front-module).
