---
name: Create and run
order: 1
---

# Create and run

The `mgremy-app` template generates a .NET solution: an API made of modules, a Worker, a database
migrator, and a gateway in front of them. One command then starts it all on your machine.

## Prerequisites

- The .NET SDK 11.0.
- Docker, which runs PostgreSQL, Redis, RabbitMQ and Keycloak in development.
- The EF Core tools, to create migrations: `dotnet tool install --global dotnet-ef`.

## Create the application

```bash
dotnet new install MGremy.Templates
dotnet new mgremy-app -n MyWiki
```

The application is created in a `MyWiki` folder. Write its name in PascalCase: `MyWiki` is used in
the names of the projects, and `myWiki` in the names of the database and of the Keycloak realm.

The template has no option of its own. These options of `dotnet new` are the useful ones:

| Option           | Does                                                   |
| ---------------- | ------------------------------------------------------ |
| `-n`, `--name`   | Name of the application                                |
| `-o`, `--output` | Folder to create it in, instead of one with its name   |
| `--dry-run`      | Lists what would be created, without creating anything |

## Run it

```bash
cd MyWiki
dotnet build MyWiki.slnx
dotnet run --project Src/AppHost
```

The AppHost is an [Aspire](https://aspire.dev) project. It starts the containers, then the Migrator,
which creates the tables. Once the Migrator is done, the API and the Worker start, then the Gateway.

The ports 5230, 5299, 5433, 5672, 6379 and 8080 must be free.

## Addresses and accounts

| What             | Address                            | Account                                   |
| ---------------- | ---------------------------------- | ----------------------------------------- |
| Application      | `http://localhost:5299/app`        | `user` or `admin`, password `password`    |
| Scalar           | `http://localhost:5299/api/scalar` | `user` or `admin`, password `password`    |
| API              | `http://localhost:5230`            | a Bearer token, without the Gateway       |
| Aspire dashboard | `http://localhost:15252`           | the link with its token is in the console |
| Keycloak         | `http://localhost:8080`            | `admin`, password `password`              |
| PostgreSQL       | `localhost:5433`                   | `postgres`, password `password`           |
| Redis            | `localhost:6379`                   | password `password`                       |
| RabbitMQ         | `localhost:5672`                   | `guest`, password `password`              |

These accounts are for development only. The browser always goes through the Gateway, on port 5299.
Scalar is the page that documents the API and lets you call it.

## Sign in

Without a front, open `http://localhost:5299/bff/login?returnUrl=/bff/user`. Sign in with `user`:
the page then shows your session. This first sign-in also creates the user in the application.

**The first user to sign in becomes superadmin**, a few seconds later: the Worker gives the role.
The next users have no permission until someone gives them a role. In Keycloak, `user` and `admin`
are two ordinary accounts: only the order matters.

In Scalar, sign in through the Gateway once first. Without the role, the routes that need a
permission answer 403.

## The front

The AppHost does not start the front. The Gateway expects it on `http://localhost:4200`, and serves
it under `/app`. Create it with the [front generators](/trellis/front/application/create), run it on
its own, and open it through the Gateway: `http://localhost:5299/app`.

## Good to know

- The data of PostgreSQL and Keycloak is kept in Docker volumes between two runs.
- Keycloak only imports its realm (`Src/AppHost/Configuration/Keycloak/Realm`) when it does not
  exist yet: after changing this file, delete the volume.
- A host can run alone, for example `dotnet run --project Src/Host/MyWiki.Host.Api`. It then uses
  the containers started by the AppHost.

## Next

- [Structure](/trellis/back/application/structure): what was generated.
- [Create a module](/trellis/back/module/create): add your own feature.
