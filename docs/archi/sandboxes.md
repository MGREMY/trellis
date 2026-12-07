# Sandboxes

> **Read this when** you change `apps/sandbox-front` or `apps/sandbox-back`, or want to try a
> library, a generator or a migration in a real application.

The sandboxes are the applications the libraries are written against: a feature is written in its
package and used in the sandbox at the same time. They are committed, and never released, sent to
Codecov or shown in the documentation.

| Sandbox              | Origin                                                                                        | Uses the packages through                              |
| -------------------- | --------------------------------------------------------------------------------------------- | ------------------------------------------------------ |
| `apps/sandbox-front` | Written by hand: the `app` and `module` generators of the plugin will come out of it          | their sources (`tsconfig.base.json` paths)             |
| `apps/sandbox-back`  | Written by hand: there is no .NET template yet. The `mgremy-app` template will come out of it | `ProjectReference` ([.NET sandbox](dotnet.md#sandbox)) |

The front and the back are two separate processes, and the AppHost never launches the front:

```bash
pnpm exec nx serve sandbox-front                        # alone: http://localhost:4300/app/
pnpm exec nx serve sandbox-front -c gateway             # with the back: http://localhost:5299/app/
dotnet run --project apps/sandbox-back/Sandbox.AppHost  # Aspire dashboard
```

## The front sandbox

A modular application using all of `@mgremy/core`, and the reference of what the generators produce.

```
apps/sandbox-front/
├── src/app/                 Composition root: bootstrap, providers (one line per module), routes, home page
├── src/fake-back/           Simulated backend, development only
├── public/                  Runtime configuration (assets/config.json), translations of the application
└── libs/                    One Nx project per library
    ├── platform/            Wiring to the backend: config, auth, errors, pagination format, toasts, translations
    ├── shell/               Layout, navigation, breadcrumb, notifications, search, 404 and forbidden pages
    └── modules/<id>/
        ├── model/           Schemas, error codes, slots: the only library another module can import
        ├── data-access/     HttpClient calls, each one receiving the error handler
        └── feature/         Descriptor (module.ts), routes, pages, translations, search, notifications
```

- Aliases: `@sandbox/platform`, `@sandbox/shell`, `@sandbox/<id>/<library>` (`tsconfig.base.json`).
- Layers: the `sandbox-*` tags (`eslint.config.mjs`), and dependency-cruiser for the imports between
  modules.
- `module.ts` is in the main bundle: it only has `import()`, besides the slots of a `model`.
- `posts` requires `blogs` and adds a tab to its page (`BLOG_DETAIL_TABS`). `blogs` uses `posts`
  when it is active (`optional`): a link and the route `/blogs/:blogId/posts`.
- What several modules display (pager, sortable header, toast) is in `platform`: a module cannot
  import the shell. Its texts are in the translations of the shell.

### Simulated backend

`nx serve sandbox-front` needs no backend: `/bff/**` and `/api/**` are answered in memory
(`fakeBack: true` in `environment.development.ts`). The query of the first page chooses the state,
everything being active by default:

| URL                                 | State                                    |
| ----------------------------------- | ---------------------------------------- |
| `/app/?modules=`                    | No module                                |
| `/app/?modules=blogs`               | `blogs` without its optional module      |
| `/app/?modules=posts`               | Nothing active: `posts` requires `blogs` |
| `/app/blogs?permissions=`           | Forbidden page                           |
| `/app/blogs?permissions=blogs:read` | Read only: no form, no `posts`           |

The first write is refused with `csrf_token_invalid` to exercise the retry, and a notification is
pushed every 30 seconds. The data are lost when the page is reloaded, and so is the query once the
router has changed page.

To use the real backend, serve the front behind the Gateway, which routes `/app/` to it:

```bash
pnpm exec nx serve sandbox-front --configuration=gateway
```

The simulated backend is behind `ngDevMode`: a production build does not contain it.

### Real-time notifications

`NOTIFICATION_STREAM` (`libs/platform`) connects to the hub of the API, with SignalR loaded on
demand. It uses a WebSocket without negotiation: the negotiation is a `POST`, which would need the
CSRF header. The API closes the connection when the access token expires, the stream connects again,
and the Gateway gives it a new token. The bell reads the stored list at each connection, so nothing
sent in between is missed.

## The back sandbox

```
apps/sandbox-back/
├── Sandbox.AppHost/               PostgreSQL, Redis, RabbitMQ, Keycloak (realm in Keycloak/) and the hosts below
├── Host/
│   ├── Sandbox.Host.Gateway/      BFF: OIDC session, CSRF, reverse proxy (/api to the API, /app to the front)
│   ├── Sandbox.Host.Api/          Endpoints of the modules, publishes messages, never connects to RabbitMQ
│   ├── Sandbox.Host.Worker/       Consumers and schedules of the same modules, without ASP.NET Core
│   └── Sandbox.Host.Migrator/     Applies the migrations, creates the superadmin role, then exits
├── Domain/Sandbox.Domain/         AppDbContext, one folder of entities for each module, migrations, SQL scripts
├── Modules/<Module>/
│   ├── Sandbox.<Module>.Contracts/     Module id, permissions, error codes, messages
│   ├── Sandbox.<Module>.Abstractions/  Definition of the module, interfaces of its services
│   ├── Sandbox.<Module>.Services/      Use cases, the only ones to query the entities of the module
│   ├── Sandbox.<Module>.Endpoints/     HTTP contracts, no reference to the Domain
│   └── Sandbox.<Module>.Consumers/     Message handlers and schedules, when it has some
├── Common/                        Pagination response, and its HTTP request
├── Sandbox.ServiceDefaults*/      Logs, OpenTelemetry and health checks, with the HTTP part apart
└── Tests/                         Sandbox.Modules.Tests (all the modules), Sandbox.Host.Gateway.Tests
```

`users`, `roles` and `notifications` are always active. `blogs` and `posts` are enabled in
`Sandbox.AppHost/appsettings.json` (`Modules`), which the AppHost gives to the API and to the
Worker: they must have the same modules. An environment variable is enough to try without one:

```bash
Modules__Posts__Enabled=false dotnet run --project apps/sandbox-back/Sandbox.AppHost
```

The users of the realm are `admin` and `user`, with the password of
`Sandbox.AppHost/appsettings.Development.json`. Nothing distinguishes them: the first one to sign in
becomes the superadmin, through a message. They can have to reload the page once, the menu being
read before the Worker has handled it.

### What shows what

| To see                                   | Look at                                                                             |
| ---------------------------------------- | ----------------------------------------------------------------------------------- |
| A service of an optional module          | `BlogResponses`: the number of posts, through `IOptionalService<IPostCountByBlogs>` |
| An endpoint that needs another module    | `GET /blogs/{id}/posts`, mapped when `posts` is active                              |
| An event                                 | `BlogCreated`, for which `posts` creates a first draft                              |
| A command, and a notification end to end | `INotificationPublisher` → `SendNotification` → Redis → `NotificationRelay` → hub   |
| A schedule with an option                | `PurgeDrafts` every day, `Modules:Posts:DraftRetention`                             |
| A cache cleared by tag                   | `UserPermissions`: the tags are the roles of the user, included ones too            |
| A rule that holds under concurrency      | `UserRoleSet`: the last superadmin, checked by the version of the role              |

### Changing it

- A migration, from `Host/Sandbox.Host.Migrator` (the connection string is required, not used):

  ```bash
  dotnet ef migrations add <Name> --project ../../Domain/Sandbox.Domain --output-dir Migrations -- --Migrator:Database:ConnectionString=unused
  ```

  Its SQL scripts go in `Domain/Sandbox.Domain/SqlScripts/<MigrationId>/{Before,After}/`.

- A module: its projects, its entities in `Domain/Sandbox.Domain/<Module>/`, one line in the
  `Program.cs` of the API and one in `WorkerModules.cs`, its `Enabled` in the AppHost, the solution.
  `ModuleBoundariesTests` fails when a project references more than the `Contracts` and
  `Abstractions` of the modules it declares.
- Every group of endpoints has `.HasApiVersion(1.0)`: without it, the requests are refused with
  a 400.

The tests run the real API and the modules of the Worker on PostgreSQL and Redis containers. The
queues are in memory: RabbitMQ itself is tested by `MGremy.Platform.Messaging.Brighter.Tests`.

```bash
pnpm exec nx test Sandbox.Modules.Tests
```

## What to try where

| To try                                   | Use                                                                                                          |
| ---------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| A library change (Angular or .NET)       | The sandbox: it sees the sources, nothing to publish                                                         |
| A generator or a migration of the plugin | A workspace created outside this repository, with the packages published to the local registry (Verdaccio)   |
| A NuGet package as a user gets it        | A project outside this repository, with `dist/packages/dotnet` as a NuGet source after `nx run-many -t pack` |

The `app` generator installs the `@mgremy/*` packages from the npm registry, at the version of the
plugin. That is what users get, and why the local registry exists: it serves the versions that are
not on npm yet, so generators and migrations can be tried as they are written
([trying the packages locally](ci-and-release.md#trying-the-packages-locally)).

## Pitfalls

- What an application owns (such as the wiring to its backend) goes in the sandbox, not in a
  package: the generators will produce it.
- A library of `libs/` is not covered by the targets of `sandbox-front`: run them all with
  `pnpm exec nx run-many -t lint typecheck test -p 'sandbox-*'`.
- A module class created outside its routes (search provider, slot component) does not have their
  providers: the component provides its API itself, the search provider creates it.
- `roles:write` lets a user give themselves any role, superadmin included: it is an administrator
  permission.
- An open tab keeps its session alive: its notification stream connects again every time the access
  token expires, so the idle timeout only counts once the tabs are closed.
- `EFCore.Design` is referenced by the Migrator only. In the Domain, the API and the Worker would
  fail at startup: EF Core loads every type of the assembly of the migrations.
