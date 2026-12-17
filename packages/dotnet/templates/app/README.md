# MyApp Backend

Modular monolith built with ASP.NET Core on .NET 11 and the `MGremy.*` packages, behind a BFF
gateway (YARP).

The Gateway is the only entry point: it serves the front under `/app`, proxies the API under `/api`
and handles the browser session under `/bff`. The browser only holds an opaque session cookie; the
tokens stay on the server and the API only receives Bearer tokens.

## Tech stack

- **Runtime**: .NET 11, C# 15
- **API**: ASP.NET Core Minimal API with API versioning, OpenAPI and Scalar (development only)
- **Database**: PostgreSQL through Entity Framework Core
- **Cache and signals between instances**: FusionCache and Redis
- **Messages**: outbox and inbox in PostgreSQL, RabbitMQ; SignalR to push to the browser
- **Schedules**: Quartz.NET, stored in PostgreSQL
- **Gateway**: YARP, OpenID Connect (Keycloak in development), server-side sessions in Redis, CSRF
  protection
- **Observability**: OpenTelemetry, Serilog, health checks

## Prerequisites

- .NET SDK 11.0 (see `global.json`)
- Docker, to run PostgreSQL, Redis, RabbitMQ and Keycloak
- The EF Core tools, to create migrations: `dotnet tool install --global dotnet-ef`

## Getting started

```bash
dotnet build MyApp.slnx
dotnet run --project Src/AppHost
```

The AppHost starts the containers, then the Migrator. Once the Migrator is done, the API and the
Worker start, then the Gateway. The ports 5230, 5299, 5433, 5672, 6379 and 8080 must be free.

| What             | Address                            | Account                                   |
| ---------------- | ---------------------------------- | ----------------------------------------- |
| Application      | `http://localhost:5299/app`        | `user` or `admin`, password `password`    |
| Scalar           | `http://localhost:5299/api/scalar` | `user` or `admin`, password `password`    |
| API              | `http://localhost:5230`            | a Bearer token, without the Gateway       |
| Front            | `http://localhost:4200`            | started on its own, opened through `/app` |
| Aspire dashboard | `http://localhost:15252`           | the link with its token is in the console |
| Keycloak         | `http://localhost:8080`            | `admin`, password `password`              |
| PostgreSQL       | `localhost:5433`                   | `postgres`, password `password`           |
| Redis            | `localhost:6379`                   | password `password`                       |
| RabbitMQ         | `localhost:5672`                   | `guest`, password `password`              |

- **The front is not started by the AppHost.** Run it on its own, on `http://localhost:4200`.
  Without it, sign in with `http://localhost:5299/bff/login?returnUrl=/bff/user`, which shows the
  session.
- **The first user to sign in becomes superadmin**, a few seconds later: the Worker gives the role.
  The next users have no permission until someone gives them a role. `user` and `admin` are two
  ordinary accounts.
- In Scalar, sign in through the Gateway once first: this is what creates the user in the
  application.
- The data of PostgreSQL and Keycloak is kept in Docker volumes. Keycloak only imports its realm
  (`Src/AppHost/Configuration/Keycloak/Realm`) into an empty volume: delete the volume after
  changing the realm.

A host can also run alone, for example `dotnet run --project Src/Host/MyApp.Host.Api`. In
`Development`, its `appsettings.Development.json` targets the containers started by the AppHost.

## Architecture

```
Src/
├── AppHost/                Aspire orchestration (development only)
├── ServiceDefaults/        Logs, OpenTelemetry, health checks of every host
├── ServiceDefaults.Http/   What an HTTP host adds: request traces, health endpoints
├── Host/
│   ├── MyApp.Host.Gateway/        BFF: reverse proxy, sessions, OIDC, CSRF
│   ├── MyApp.Host.Api/            The endpoints of the modules
│   ├── MyApp.Host.Api.Contracts/  Requests and responses shared by the endpoints (pagination, search)
│   ├── MyApp.Host.Worker/         The messages and the schedules of the modules
│   └── MyApp.Host.Migrator/       Applies the migrations, creates the superadmin role, then exits
├── Modules/                Users, Roles, Notifications
├── Domain/
│   ├── MyApp.Domain.Models/          Entities and AppDbContext
│   ├── MyApp.Domain.Migrations/      Migrations
│   └── MyApp.Domain.Specifications/  Reusable query conditions
└── Services/               What the services share: pagination contracts, helpers and source generator
```

### Modules

A module has up to five projects:

| Project                 | Content                                              | Used by                  |
| ----------------------- | ---------------------------------------------------- | ------------------------ |
| `<Module>.Contracts`    | Id, permissions, error codes, messages               | every module             |
| `<Module>.Abstractions` | Definition of the module, interfaces of its services | the modules that call it |
| `<Module>.Services`     | The use cases                                        | the API and the Worker   |
| `<Module>.Endpoints`    | Routes, HTTP requests and responses                  | the API only             |
| `<Module>.Consumers`    | Message handlers and schedules                       | the Worker only          |

- A module never uses the `Services` of another one: it calls the interfaces of its `Abstractions`,
  or handles the messages of its `Contracts`.
- The modules share one database and one `AppDbContext`.
- The hosts declare the modules in their `Program.cs`. They also choose the engines (PostgreSQL,
  Redis, RabbitMQ).
- The Gateway references no module: it only knows the API through HTTP.

### Adding a module

From the root of the repository:

```bash
dotnet new mgremy-module -n Blogs --app MyApp
```

It creates an empty module: its projects, its id, the permissions `blogs:read` and `blogs:write`,
and the methods where its services and its endpoints go. It has no entity, no service and no route:
they are yours to write, as in the native modules. Then do what the command prints: it gives the
lines to add to the solution, the `Program.cs` and the `appsettings.Development.json` of the API and
of the Worker.

The native modules are always active. The other ones are active in a host when
`Modules:<Module>:Enabled` is `true` in its configuration: enable them in both the API and the
Worker, in `appsettings.Development.json` on your machine, and with the environment variable
`Modules__<Module>__Enabled` everywhere else.

### From the API to the Worker

1. A service of the API publishes a message. It is saved in the outbox, by the same
   `SaveChangesAsync` as the data.
2. The Worker reads the outbox and sends the message to RabbitMQ. The API never connects to
   RabbitMQ.
3. The Worker runs the handlers, in a transaction. The inbox ignores a message delivered twice.
4. A handler that fails is tried again 3 times, then the message goes to the error queue,
   `<queue>.errors`.

## Native modules

Routes as seen by the browser, through the Gateway. Every route needs a signed-in user.

| Route                                         | Permission    | Does                                                                                |
| --------------------------------------------- | ------------- | ----------------------------------------------------------------------------------- |
| `GET /api/users/me`                           |               | The current user                                                                    |
| `QUERY /api/users`                            | `users:read`  | List of users, paginated. Also `GET /api/users/search?q=` and `GET /api/users/{id}` |
| `DELETE /api/users/{id}`                      | `users:write` | Deletes a user, who cannot sign in any more                                         |
| `POST /api/users/sync`                        |               | Called by the Gateway at each sign-in                                               |
| `GET /api/roles/me/permissions`               |               | Permissions of the current user                                                     |
| `QUERY /api/roles`                            | `roles:read`  | List of roles, paginated. Also `GET /api/roles/search?q=` and `GET /api/roles/{id}` |
| `GET /api/roles/{id}/permissions`             | `roles:read`  | Every permission, given to the role or not                                          |
| `POST /api/roles`                             | `roles:write` | Creates a role                                                                      |
| `PUT /api/roles/{id}`                         | `roles:write` | Renames a role                                                                      |
| `DELETE /api/roles/{id}`                      | `roles:write` | Deletes a role                                                                      |
| `PUT /api/roles/{id}/permissions/{key}`       | `roles:write` | Gives or takes back a permission                                                    |
| `PUT /api/roles/{id}/inclusions/{includedId}` | `roles:write` | Includes the permissions of another role                                            |
| `PUT /api/roles/{id}/users/{userId}`          | `roles:write` | Gives or takes back the role of a user                                              |
| `GET /api/notifications`                      |               | The last 50 notifications of the user                                               |
| `PUT /api/notifications/{id}/read`            |               | Marks a notification as read                                                        |
| `/api/notifications/hub`                      |               | SignalR hub, WebSockets only                                                        |

- A `QUERY` takes its page in the body: `{ "pageNumber": 1, "pageSize": 15 }`, with optional
  `sortRequests` and `filterRequests`.
- The `PUT` routes that give or take back something have the body `{ "granted": true }` or
  `{ "granted": false }`.
- The `superadmin` role has every permission and cannot be changed.
- A change sent with the session cookie needs the `X-XSRF-TOKEN` header, with the value of the
  `XSRF-TOKEN` cookie issued by `GET /bff/user`.
- Every night at 3:00 UTC, the Worker deletes the notifications read for more than 90 days.

### Sending a notification

Inject `INotificationPublisher` (`MyApp.Modules.Notifications.Abstractions`) in a service or a
message handler. The notification is sent by the next `SaveChangesAsync`, and never if that save
fails. The `Orders` module below is an example:

```csharp
await _notificationPublisher.PublishToUserAsync(
    userId: order.UserId,
    module: OrdersModule.Id,
    type: "order-shipped",
    payload: new { orderId = order.Id },
    ct: ct);

await _db.SaveChangesAsync(ct);
```

- The payload holds data, never a text: the front translates it.
- `persistent: false` pushes the notification once, without storing it.
- Add `NotificationsModule.Id` to `Requires`, in the definition of the calling module.
- The browser receives it from the hub, with the method `notification`.

### Adding a permission

1. Add it to the permissions of the module, in its `Contracts`:

   ```csharp
   public const string Export = $"{UsersModule.Id}:export";

   public static readonly IReadOnlyList<string> All = [Read, Write, Export];
   ```

2. Require it on the endpoint: `.RequirePermission(UsersPermissions.Export)`.

There is no migration: the permission is in `GET /api/roles/{id}/permissions` at the next start. The
superadmins have it at once. Give it to the other roles with
`PUT /api/roles/{id}/permissions/users:export`.

## Configuration

Each host reads its own section, from environment variables (`__` as separator, for example
`Api__Database__ConnectionString`) or from its `appsettings` files:

- `appsettings.json` declares the keys with empty values: a host refuses to start while a required
  one is missing, and lists the missing keys;
- `appsettings.Development.json` contains the local development values. The AppHost overrides them
  with its own.

### API

| Key                                  | Required | Meaning                                                      |
| ------------------------------------ | -------- | ------------------------------------------------------------ |
| `Api:Database:ConnectionString`      | yes      | PostgreSQL                                                   |
| `Api:Cache:ConnectionString`         | yes      | Redis: cache and signals. The same one as the Worker         |
| `Api:Auth:Authority`                 | yes      | Address of the realm that issues the tokens                  |
| `Api:Auth:Audience`                  | yes      | Audience of the tokens (`myApp-back`)                        |
| `Api:ForwardedHeaders:KnownNetworks` | no       | Networks of the trusted proxies: the Gateway (array of CIDR) |
| `Modules:<Module>:Enabled`           | no       | Runs the module (`false`). Not for the native ones           |

### Gateway

| Key                                      | Required | Meaning                                                           |
| ---------------------------------------- | -------- | ----------------------------------------------------------------- |
| `Gateway:Clusters:back`                  | yes      | Address of the API                                                |
| `Gateway:Clusters:front`                 | yes      | Address of the front                                              |
| `Gateway:Cache:ConnectionString`         | yes      | Redis: sessions and Data Protection keys                          |
| `Gateway:Auth:Authority`                 | yes      | Address of the realm                                              |
| `Gateway:Auth:ClientId`                  | yes      | Confidential client of the Gateway (`myApp-bff`)                  |
| `Gateway:Auth:ClientSecret`              | yes      | Its secret                                                        |
| `Gateway:Auth:Scopes`                    | yes      | Scopes (array), with `openid` and never `offline_access`          |
| `Gateway:Auth:Audience`                  | yes      | Audience of the Bearer tokens of the other clients (`myApp-back`) |
| `Gateway:Session:IdleTimeout`            | yes      | End of an idle session (`00:30:00`), as in Keycloak               |
| `Gateway:ForwardedHeaders:KnownNetworks` | no       | Networks of the proxies in front of the Gateway (array of CIDR)   |

### Worker

| Key                                                | Required | Meaning                                                    |
| -------------------------------------------------- | -------- | ---------------------------------------------------------- |
| `Worker:Database:ConnectionString`                 | yes      | PostgreSQL                                                 |
| `Worker:Cache:ConnectionString`                    | yes      | Redis: cache and signals. The same one as the API          |
| `Worker:MessageBroker:ConnectionString`            | yes      | RabbitMQ: `amqp://user:password@host:port` or `amqps://`   |
| `Modules:<Module>:Enabled`                         | no       | Runs the module (`false`). Not for the native ones         |
| `Modules:Notifications:Retention`                  | no       | How long a read notification is kept (`90.00:00:00`)       |
| `Modules:<Module>:Schedules:<Command>`             | no       | Cron of a schedule, in UTC, instead of the one in the code |
| `Modules:<Module>:Consumers:<Message>:Parallelism` | no       | Messages handled at the same time (1)                      |

### Migrator

`Migrator:Database:ConnectionString`, required: PostgreSQL, with a user allowed to create the
tables.

The API, the Gateway and the Worker send their logs, traces and metrics to
`OTEL_EXPORTER_OTLP_ENDPOINT` (OTLP over gRPC) when it is set.

## Database migrations

The migrations are in `Src/Domain/MyApp.Domain.Migrations/Migrations`. The first one, `Initial`,
creates the tables of the native modules, the outbox and the inbox. After changing an entity, create
a migration:

```bash
dotnet ef migrations add <MigrationName> --project Src/Domain/MyApp.Domain.Migrations --startup-project Src/Host/MyApp.Host.Migrator --output-dir Migrations
```

- **Only the Migrator applies the migrations**, in every environment. With Aspire, it runs at each
  start.
- The API and the Worker refuse to start while a migration is not applied, and list the missing
  ones.
- The tables of Quartz are not in the migrations: the Worker creates them when it starts.

A migration can run SQL scripts before and after its own operations. Put them in a `Before` or
`After` folder, under a folder with the name of the migration file, without extension. They run in
the order of their path; a script named `*.no-transaction.sql` runs outside of the transaction. They
are not reverted with the migration. For example:
`Src/Domain/MyApp.Domain.Migrations/SqlScripts/20261118093000_AddProduct/After/01_seed.sql`.

### Using another database

The entities use no type of PostgreSQL: a JSON value is stored as a text, and the ids are created by
the application. One thing depends on PostgreSQL: **the version of the entities** (`IVersioned`),
which detects two changes made at the same time. Databases have no common mechanism for it:

| Database   | Version                                                                                |
| ---------- | -------------------------------------------------------------------------------------- |
| PostgreSQL | `uint` with `IsRowVersion()`: the system column `xmin`                                 |
| SQL Server | `byte[]` with `IsRowVersion()`: a `rowversion` column                                  |
| The others | a number with `IsConcurrencyToken()`, that the application increments before each save |

Change `IVersioned` and its mapping in `MyApp.Domain.Models`, then the type of the version in the
requests and the responses. The rest is the choice of the provider: `UseNpgsql` in
`MyApp.Domain.Models`, the store of Quartz in the Worker, the container of the AppHost, and the
migrations, to create again.

## Docker

One image per host, built from the root of the repository:

```bash
docker build -f docker/migrator/Dockerfile -t migrator .
docker build -f docker/myApp/Dockerfile -t api .
docker build -f docker/worker/Dockerfile -t worker .
docker build -f docker/gateway/Dockerfile -t gateway .
```

The API and the Gateway listen on port `8080`. The Worker and the Migrator listen to nothing.

**Run the Migrator first** and wait for its end. It exits with `0` once the database is up to date,
with another code on error. Then start the API and the Worker, then the Gateway.

The containers run in the `Production` environment: every required setting must be given. An array
takes one variable per item, with its index. Only the Gateway publishes a port:

```yaml
services:
  migrator:
    image: migrator
    environment:
      Migrator__Database__ConnectionString: 'Host=postgres;Username=app;Password=secret;Database=myApp'
    depends_on:
      postgres: { condition: service_healthy }

  api:
    image: api
    restart: unless-stopped
    environment:
      Api__Database__ConnectionString: 'Host=postgres;Username=app;Password=secret;Database=myApp'
      Api__Cache__ConnectionString: 'redis:6379,password=secret'
      Api__Auth__Authority: 'https://auth.example.com/realms/myApp'
      Api__Auth__Audience: 'myApp-back'
      Api__ForwardedHeaders__KnownNetworks__0: '172.16.0.0/12'
    depends_on:
      migrator: { condition: service_completed_successfully }

  worker:
    image: worker
    restart: unless-stopped
    environment:
      Worker__Database__ConnectionString: 'Host=postgres;Username=app;Password=secret;Database=myApp'
      Worker__Cache__ConnectionString: 'redis:6379,password=secret'
      Worker__MessageBroker__ConnectionString: 'amqp://app:secret@rabbitmq:5672'
    depends_on:
      migrator: { condition: service_completed_successfully }

  gateway:
    image: gateway
    restart: unless-stopped
    ports:
      - '8080:8080'
    environment:
      Gateway__Clusters__back: 'http://api:8080'
      Gateway__Clusters__front: 'http://front:8080'
      Gateway__Cache__ConnectionString: 'redis:6379,password=secret'
      Gateway__Auth__Authority: 'https://auth.example.com/realms/myApp'
      Gateway__Auth__ClientId: 'myApp-bff'
      Gateway__Auth__ClientSecret: '<from your secret store>'
      Gateway__Auth__Scopes__0: 'openid'
      Gateway__Auth__Scopes__1: 'profile'
      Gateway__Auth__Scopes__2: 'email'
      Gateway__Auth__Audience: 'myApp-back'
      Gateway__Session__IdleTimeout: '00:30:00'
      Gateway__ForwardedHeaders__KnownNetworks__0: '10.0.0.0/8'
    depends_on: [api]

  postgres:
    image: postgres:17
    environment: { POSTGRES_USER: app, POSTGRES_PASSWORD: secret, POSTGRES_DB: myApp }
    volumes: ['postgres:/var/lib/postgresql/data']
    healthcheck:
      test: ['CMD', 'pg_isready', '-h', 'localhost', '-U', 'app']
  redis:
    image: redis:8
    command: redis-server --requirepass secret --appendonly yes
    volumes: ['redis:/data']
  rabbitmq:
    image: rabbitmq:4
    hostname: rabbitmq
    environment: { RABBITMQ_DEFAULT_USER: app, RABBITMQ_DEFAULT_PASS: secret }
    volumes: ['rabbitmq:/var/lib/rabbitmq']

volumes: { postgres: {}, redis: {}, rabbitmq: {} }
```

The front and Keycloak are not in this example. Use your own networks for the `KnownNetworks`: the
proxy in front of the Gateway for the Gateway, the network of the Gateway for the API.

### The proxy in front of the Gateway

The Gateway serves plain HTTP/1.1 on `8080`: TLS ends at the proxy in front of it. The browser must
use HTTPS, since the cookies are `Secure` outside development. The proxy must:

- send `X-Forwarded-Proto`, and be in `Gateway:ForwardedHeaders:KnownNetworks`. Otherwise the
  Gateway believes it is in HTTP, and the sign-in fails;
- let the WebSockets through, for `/api/notifications/hub`. Traefik does it alone; nginx needs the
  `Upgrade` and `Connection` headers:

```nginx
map $http_upgrade $connection_upgrade { default upgrade; "" close; }   # in the http block

location / {
    proxy_pass http://gateway:8080;
    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection $connection_upgrade;
}
```

### Notes

- The realm of `Src/AppHost` is for development only. In production, the `myApp-bff` client needs
  the redirect URI `/signin-oidc`, the post-logout URIs `/signout-callback-oidc` and
  `/app/account-unavailable`, the back-channel logout URL `/bff/backchannel`, and a mapper adding
  the audience `myApp-back`. The authority must be in HTTPS.
- The sessions and the Data Protection keys are in Redis: several Gateways need no sticky session,
  and a restart keeps the users signed in. If Redis loses its data, everyone signs in again.
- The API and the Worker can also run in several instances. They must share the same Redis.
- The API and the Gateway answer on `/alive` (the process responds) and `/health` (the API also
  checks PostgreSQL and Redis). The Worker has no health endpoint.
- Keep the passwords and the client secret in the secret store of your orchestrator: environment
  variables are visible with `docker inspect`.
