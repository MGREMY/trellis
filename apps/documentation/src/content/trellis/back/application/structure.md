---
name: Structure
order: 2
---

# Structure

The application is a modular monolith: the features are modules, in one solution and one database.
The hosts are the programs that run them.

## The hosts

| Host       | Does                                                                             |
| ---------- | -------------------------------------------------------------------------------- |
| `Gateway`  | The only entry point of the browser: the session, the sign-in, the proxy         |
| `Api`      | Serves the endpoints of the modules                                              |
| `Worker`   | Handles the messages of the modules and runs their schedules. It has no endpoint |
| `Migrator` | Applies the migrations, creates the superadmin role, then exits                  |
| `AppHost`  | Starts everything in development. It is never deployed                           |

The Gateway serves three paths:

| Path   | Goes to                                                       |
| ------ | ------------------------------------------------------------- |
| `/app` | the front                                                     |
| `/api` | the API, without the `/api` prefix: `/api/users` is `/users`  |
| `/bff` | the Gateway itself: `login`, `logout` and `user`, the session |

The browser only holds a session cookie. The tokens stay on the server: the Gateway adds the access
token to each request it sends to the API.

## The projects

```text
Src/
├── AppHost/                           Starts everything in development
├── ServiceDefaults/                   Logs, OpenTelemetry, health checks of every host
├── ServiceDefaults.Http/              What an HTTP host adds: request traces, health endpoints
├── Host/
│   ├── MyWiki.Host.Gateway/
│   ├── MyWiki.Host.Api/
│   ├── MyWiki.Host.Api.Contracts/     Requests and responses shared by the endpoints (pagination, search)
│   ├── MyWiki.Host.Worker/
│   └── MyWiki.Host.Migrator/
├── Modules/                           Users, Roles, Notifications, then yours
├── Domain/
│   ├── MyWiki.Domain.Models/          Entities and AppDbContext
│   ├── MyWiki.Domain.Migrations/      Migrations
│   └── MyWiki.Domain.Specifications/  Reusable query conditions
└── Services/                          What the services share: pagination contracts and source generator
```

## A module

A module is split in up to five projects, so that each one is only seen by those who need it:

| Project                         | Content                                              | Used by                  |
| ------------------------------- | ---------------------------------------------------- | ------------------------ |
| `MyWiki.Modules.X.Contracts`    | Id, permissions, error codes, messages               | every module             |
| `MyWiki.Modules.X.Abstractions` | Definition of the module, interfaces of its services | the modules that call it |
| `MyWiki.Modules.X.Services`     | The use cases                                        | the API and the Worker   |
| `MyWiki.Modules.X.Endpoints`    | Routes, HTTP requests and responses                  | the API only             |
| `MyWiki.Modules.X.Consumers`    | Message handlers and schedules                       | the Worker only          |

`Users` has no `Consumers`: it handles no message.

## Dependency rules

- A module never uses the `Services` of another module. It calls the interfaces of its
  `Abstractions`, or handles the messages of its `Contracts`.
- The modules share one database and one `AppDbContext`. The entities are in `Domain`, not in the
  modules.
- A service never returns an HTTP type, and an endpoint never exposes a service type: each has its
  own requests and responses.
- The hosts choose the engines (PostgreSQL, Redis, RabbitMQ) and declare the modules, in their
  `Program.cs`.
- The Gateway references no module: it only knows the API through HTTP.

## Path of a request

1. The browser calls `GET /api/users/me` with its session cookie.
2. The Gateway reads the session, renews the access token when it is about to expire, and sends
   `GET /users/me` to the API with the token.
3. The API checks the token, then the permission of the route and the body of the request when there
   are any.
4. The endpoint calls a service, through its interface.
5. The service reads or writes the database, and returns a value or an error.
6. The endpoint turns it into an HTTP response.

When the browser sends a change, the Gateway also checks the `X-XSRF-TOKEN` header. It must have the
value of the `XSRF-TOKEN` cookie, which `GET /bff/user` issues. A client that sends its own Bearer
token needs neither the cookie nor this header.

## Path of a message

Some work does not have to be done during the request. The API leaves it to the Worker, with a
message:

1. A service publishes a message. It is saved in a table, the outbox, by the same `SaveChangesAsync`
   as the data: both are saved, or none.
2. The Worker reads the outbox and sends the message to RabbitMQ. The API never connects to
   RabbitMQ.
3. The Worker runs the handlers of the message, each in a transaction. A message delivered twice is
   handled once.
4. A handler that fails is tried again 3 times, then the message goes to an error queue,
   `<queue>.errors`.

See [messages and notifications](/trellis/back/module/messages) to write one.

## The packages behind it

The template is built on the `MGremy.*` packages, which are documented apart:
[modules](/trellis/back/packages/modules), [HTTP](/trellis/back/packages/http),
[Entity Framework](/trellis/back/packages/entity-framework),
[caching](/trellis/back/packages/caching), [realtime](/trellis/back/packages/realtime),
[scheduling](/trellis/back/packages/scheduling), [messaging](/trellis/back/packages/messaging) and
[specifications](/trellis/back/packages/specifications).
