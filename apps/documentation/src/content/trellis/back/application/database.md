---
name: Database
order: 5
---

# Database

The application has one PostgreSQL database and one `AppDbContext`, shared by the modules. Its
tables are created by EF Core migrations, which only the Migrator applies.

## Create a migration

After changing an entity, from the root of the application:

```bash
dotnet ef migrations add AddBlogs --project Src/Domain/MyWiki.Domain.Migrations --startup-project Src/Host/MyWiki.Host.Migrator --output-dir Migrations
```

The migration is created in `Src/Domain/MyWiki.Domain.Migrations/Migrations`. Read it before you
commit it. The first one, `Initial`, creates the tables of the native modules and of the messages.

To write the entity itself, see [entity and migration](/trellis/back/module/data).

## The Migrator

The Migrator applies the missing migrations, creates the `superadmin` role when it does not exist,
then exits. With the AppHost, it runs at each start. Elsewhere, run it before the API and the
Worker.

The API and the Worker never change the tables. They refuse to start while a migration is not
applied, and list the missing ones.

The tables of the schedules (Quartz) are not in the migrations: the Worker creates them when it
starts.

## SQL scripts

A migration can run SQL scripts, before or after its own operations. Put them in a folder with the
exact name of the migration file, without its extension:

```text
Src/Domain/MyWiki.Domain.Migrations/SqlScripts/
└── 20261217164042_AddBlogs/
    ├── Before/
    └── After/
        └── 01_seed.sql
```

- They run in the order of their path: number them.
- A script named `*.no-transaction.sql` runs outside of the transaction of the migration.
- Reverting the migration does not revert them.
- A folder that matches no migration is ignored, without an error.

## Use another database

The entities use no type of PostgreSQL: a JSON value is stored as a text, and the application
creates the ids. This is what you have to change:

| What                        | Where                                                                       |
| --------------------------- | --------------------------------------------------------------------------- |
| The provider (`UseNpgsql`)  | `Extensions/Extension.cs` of `MyWiki.Domain.Models`                         |
| The version of the entities | `IVersioned` in `MyWiki.Domain.Models`, see below                           |
| The health check            | `HealthCheckConfiguration.cs` of the API (`AddNpgSql`)                      |
| The store of the schedules  | `SchedulingConfiguration.cs` of the Worker                                  |
| The development container   | `PostgresContainer.cs` of the AppHost, and the projects that receive it     |
| The connection strings      | `appsettings.Development.json` of the API, the Worker and the Migrator      |
| The packages                | `Directory.Packages.props`, and the projects that reference the Npgsql ones |
| The migrations              | Delete them, then create `Initial` again: they hold the types of PostgreSQL |

The packages only have a store of schedules for PostgreSQL: for another database, write yours, see
[scheduling](/trellis/back/packages/scheduling).

### The version of the entities

`IVersioned` detects two changes made at the same time. Databases have no common way to do it:

| Database   | Version                                                                                |
| ---------- | -------------------------------------------------------------------------------------- |
| PostgreSQL | `uint` with `IsRowVersion()`: the system column `xmin`                                 |
| SQL Server | `byte[]` with `IsRowVersion()`: a `rowversion` column                                  |
| The others | a number with `IsConcurrencyToken()`, that the application increments before each save |

When its type changes, change it in the requests and the responses that hold a version too.
