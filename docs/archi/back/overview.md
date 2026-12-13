# Back overview

> **Read this when** you add a .NET package, change a `Directory.*.props`, a NuGet dependency or the
> solution, or run the .NET projects through Nx.

The `MGremy.*` NuGet packages live in `packages/dotnet`. They are the platform of a modular
monolith: the modules of the application ([modules](../common/modules.md)) are composed in hosts (an
API, a Worker), and the packages give them what they share. Nx drives them through the official
[`@nx/dotnet`](https://nx.dev/docs/technologies/dotnet/introduction) plugin: it reads the `.csproj`
files with MSBuild and infers the projects, their dependencies and their targets.

## Packages

| Package                                          | Depends on                                               | Content                                                                     |
| ------------------------------------------------ | -------------------------------------------------------- | --------------------------------------------------------------------------- |
| `MGremy.Specifications`                          | nothing                                                  | Composable specifications (expression trees), applied to any `IQueryable`   |
| `MGremy.Platform.Abstractions`                   | nothing                                                  | Contracts: modules, actors, use cases, startup checks                       |
| `MGremy.Platform`                                | Abstractions                                             | `AddModules`: composes the modules in any host, runs the startup checks     |
| `MGremy.Platform.AspNetCore`                     | Platform, ASP.NET Core, Asp.Versioning, FluentValidation | The modules over HTTP ([aspnetcore](aspnetcore.md))                         |
| `MGremy.Platform.EntityFrameworkCore`            | Abstractions, EF Core Relational                         | Refuses to start with pending migrations ([data](data.md))                  |
| `MGremy.Platform.AspNetCore.EntityFrameworkCore` | AspNetCore, EF Core Relational                           | 409 on a concurrency conflict ([data](data.md))                             |
| `MGremy.Platform.Caching.*`                      | Abstractions, FusionCache, Redis                         | One cache per module ([caching](caching.md))                                |
| `MGremy.Platform.Storage.*`                      | Abstractions, AWSSDK.S3                                  | Named file storages, one folder per module ([storage](storage.md))          |
| `MGremy.Platform.Realtime.*`                     | StackExchange.Redis                                      | Short-lived signals to every instance ([realtime](realtime.md))             |
| `MGremy.Platform.Scheduling.*`                   | Abstractions, Quartz.NET                                 | Tasks of the modules on a cron ([scheduling](scheduling.md))                |
| `MGremy.Platform.Messaging.*`                    | Platform, EF Core Relational, RabbitMQ.Client            | Messages between modules: outbox, inbox, broker ([messaging](messaging.md)) |

Each domain (caching, storage, realtime, scheduling, messaging) is split in a contract package
(`*.Abstractions`), the only one a module references, and engine packages the host chooses
([domains](domains.md)).

## Layout

```
MGremy.slnx                              Solution (Rider opens it): folders /Packages/ and /Tests/, one sub-folder per domain
global.json                              .NET SDK 11.0.100 (latestFeature), Microsoft.Testing.Platform runner
packages/dotnet/
├── Directory.Build.props                Shared settings: net11.0, nullable, XML docs, version, package metadata, Nx tags
├── Directory.Packages.props             Central package management: every NuGet version
├── MGremy.Specifications/
├── Platform/
│   ├── MGremy.Platform.Abstractions/
│   ├── MGremy.Platform/
│   ├── MGremy.Platform.AspNetCore/
│   ├── MGremy.Platform.EntityFrameworkCore/
│   ├── MGremy.Platform.AspNetCore.EntityFrameworkCore/
│   ├── Caching/                         MGremy.Platform.Caching.{Abstractions, FusionCache, FusionCache.Redis}
│   ├── Storage/                         MGremy.Platform.Storage.{Abstractions, Local, S3}
│   ├── Realtime/                        MGremy.Platform.Realtime.{Abstractions, Redis}
│   ├── Scheduling/                      MGremy.Platform.Scheduling.{Abstractions, Quartz}
│   └── Messaging/                       MGremy.Platform.Messaging.{Abstractions, (core), Storage.EntityFrameworkCore, Transport.RabbitMq}
└── tests/                               The same tree, one <Package>.Tests per package (see tests.md)
    ├── Directory.Build.props            Test settings: not packable, no XML docs, xUnit v3 stack for *.Tests
    ├── testconfig.json                  coverlet.MTP settings (Cobertura)
    ├── MGremy.Tests.Shared/             Categories, convention test, container fixtures, test databases
    └── Platform/TestModules/            The "samples" module (Contracts, Abstractions, Services, Host) of the platform tests
```

A folder is a namespace: `Platform/Caching/MGremy.Platform.Caching.Abstractions/Extensions` is
`MGremy.Platform.Caching.Abstractions.Extensions`.

## Settings

- **`Directory.Build.props`** holds every shared setting. A `.csproj` only declares what is specific
  to it: `PackageId`, `Description`, `PackageTags`, its references. Project names, assembly names
  and root namespaces are the package id.
- **Versions**: central package management (`Directory.Packages.props`). A `PackageReference` never
  carries a `Version`: add a `PackageVersion` instead.
- **Package version**: a single `<Version>` in `Directory.Build.props`, the same as the npm
  packages. `nx release` bumps both: never change it by hand
  ([release](../common/ci-and-release.md#release)).
- **XML docs**: `CS1591` is an error in the packages: every public API says what it does (purpose,
  parameters, return value, exceptions), never how. Test projects are exempt.
- **Nx tags**: the `NxTag` items give every .NET project the `dotnet` and `scope:dotnet` tags: a
  `dotnet` project only depends on `dotnet` projects (`eslint.config.mjs`).

## Commands

Restore once, and again after any change of a `.csproj` or of a `Directory.*.props`: the inferred
targets run `dotnet build --no-restore` and `dotnet test --no-restore`.

```bash
dotnet restore MGremy.slnx
pnpm exec nx show projects
pnpm exec nx run-many -t build test pack -p 'MGremy.*'
pnpm exec nx test MGremy.Platform.Caching.FusionCache.Redis.Tests
```

| Projects                                      | Targets                                            |
| --------------------------------------------- | -------------------------------------------------- |
| packages, `MGremy.Tests.Shared`, test modules | `build`, `build:release`, `pack`, `clean`, `watch` |
| `*.Tests`                                     | `build`, `build:release`, `test`, `clean`, `watch` |

`pack` builds in Release and writes the `.nupkg` files to `dist/packages/dotnet`. Only the published
packages produce one: the test projects are `IsPackable=false`.

The tests can also run without Nx, like in any .NET repository ([tests](tests.md)):

```bash
dotnet test --solution MGremy.slnx                                  # every test (Docker required)
dotnet test --solution MGremy.slnx --filter-trait "Category=Unit"   # unit tests only, no Docker
```

## Adding a package

1. Create `packages/dotnet/Platform/<Domain>/MGremy.Platform.<Domain>.<Name>/` with its `.csproj`:
   only its `PackageId`, `Description`, `PackageTags` and references.
2. Create its test project at the same place under `packages/dotnet/tests/`, with
   `Conventions/TestConvention.Unit.cs` ([tests](tests.md)).
3. Add both to `MGremy.slnx`, in the folders of their domain, and any new NuGet version to
   `Directory.Packages.props`.
4. Add its name to `release.projects` (`nx.json`): `nx release` versions it. `publish.yml` packs
   every .NET project that is not a test project: one that must not be published sets
   `<IsPackable>false</IsPackable>`, like the test helpers
   (`packages/dotnet/tests/Directory.Build.props`).
5. `dotnet restore MGremy.slnx`, then `pnpm exec nx run-many -t build test pack -p 'MGremy.*'`.

## Pitfalls

- A target failing with `NETSDK1004` (assets file not found) means the restore was not run: run
  `dotnet restore MGremy.slnx`.
- A `.csproj` outside `packages/dotnet` is not an Nx project: the `@nx/dotnet` entry of `nx.json`
  only includes `packages/dotnet/**`.
- A `PackageReference` with a `Version` fails the restore (central package management).
- A package missing from `release.projects` is still packed and published, but its changes do not
  bump the version ([release](../common/ci-and-release.md#version-actions)).
