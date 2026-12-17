---
name: Configuration
order: 4
---

# Configuration

Each host reads its own section: `Api`, `Gateway`, `Worker` or `Migrator`. The modules have theirs,
`Modules`, read by the API and the Worker.

## Where the values come from

| Source                         | Holds                                                                |
| ------------------------------ | -------------------------------------------------------------------- |
| `appsettings.json`             | Every key of the host, the required ones empty                       |
| `appsettings.Development.json` | The values of your machine. The AppHost replaces most of them        |
| Environment variables          | The values of the other environments, with `__` between the sections |

`Api:Database:ConnectionString` is the variable `Api__Database__ConnectionString`. An array takes
one variable per item, with its index: `Gateway__Auth__Scopes__0`, `Gateway__Auth__Scopes__1`.

## Checked at start

A host refuses to start while a required setting is missing, and lists all the missing ones at once:

```text
Missing configuration: Api:Database:ConnectionString, Api:Auth:Authority
```

The classes of the settings are in each host, such as `ApiOption` and its `ApiOptionValidator`. To
add a required setting, add it to both, and to `appsettings.json`.

## API

| Key                                  | Required | Meaning                                                  |
| ------------------------------------ | -------- | -------------------------------------------------------- |
| `Api:Database:ConnectionString`      | yes      | PostgreSQL                                               |
| `Api:Cache:ConnectionString`         | yes      | Redis: cache and signals. The same one as the Worker     |
| `Api:Auth:Authority`                 | yes      | Address of the Keycloak realm that issues the tokens     |
| `Api:Auth:Audience`                  | yes      | Audience of the tokens (`myWiki-back`)                   |
| `Api:ForwardedHeaders:KnownNetworks` | no       | Networks of the trusted proxies: the Gateway (CIDR list) |

## Gateway

| Key                                      | Required | Meaning                                                     |
| ---------------------------------------- | -------- | ----------------------------------------------------------- |
| `Gateway:Clusters:back`                  | yes      | Address of the API                                          |
| `Gateway:Clusters:front`                 | yes      | Address of the front                                        |
| `Gateway:Cache:ConnectionString`         | yes      | Redis: sessions, and the keys protecting them               |
| `Gateway:Auth:Authority`                 | yes      | Address of the Keycloak realm                               |
| `Gateway:Auth:ClientId`                  | yes      | Keycloak client of the Gateway (`myWiki-bff`)               |
| `Gateway:Auth:ClientSecret`              | yes      | Its secret                                                  |
| `Gateway:Auth:Scopes`                    | yes      | Scopes (list), `openid` among them                          |
| `Gateway:Auth:Audience`                  | yes      | Audience of the tokens of the clients without a session     |
| `Gateway:Session:IdleTimeout`            | yes      | End of an unused session (`00:30:00`)                       |
| `Gateway:ForwardedHeaders:KnownNetworks` | no       | Networks of the proxies in front of the Gateway (CIDR list) |

Keep `IdleTimeout` equal to the "SSO Session Idle" of Keycloak. Never ask for the `offline_access`
scope: its tokens outlive the session.

The routes of the proxy are in `Config/reverse-proxy.json`.

## Worker

| Key                                     | Required | Meaning                                                  |
| --------------------------------------- | -------- | -------------------------------------------------------- |
| `Worker:Database:ConnectionString`      | yes      | PostgreSQL                                               |
| `Worker:Cache:ConnectionString`         | yes      | Redis: cache and signals. The same one as the API        |
| `Worker:MessageBroker:ConnectionString` | yes      | RabbitMQ: `amqp://user:password@host:port` or `amqps://` |

## Migrator

| Key                                  | Required | Meaning                                              |
| ------------------------------------ | -------- | ---------------------------------------------------- |
| `Migrator:Database:ConnectionString` | yes      | PostgreSQL, with a user allowed to create the tables |

## Modules

`<Module>` is the id of the module in PascalCase, `<Type>` the name of a C# type.

| Key                                             | Host        | Meaning                                                    |
| ----------------------------------------------- | ----------- | ---------------------------------------------------------- |
| `Modules:<Module>:Enabled`                      | API, Worker | Runs the module (`false`). Not for the native modules      |
| `Modules:<Module>:Schedules:<Type>`             | Worker      | Cron of a schedule, in UTC, instead of the one of the code |
| `Modules:<Module>:Consumers:<Type>:Parallelism` | Worker      | Messages of this type handled at the same time (`1`)       |
| `Modules:Notifications:Retention`               | Worker      | How long a read notification is kept (`90.00:00:00`)       |

## Logs, traces and metrics

Every host writes its logs to the console. The API, the Gateway and the Worker also send their logs,
traces and metrics to `OTEL_EXPORTER_OTLP_ENDPOINT` (OTLP over gRPC) when this variable is set.
Aspire sets it in development.
