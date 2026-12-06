# .NET packages

> **Read this when** you add or change a .NET package, its tests, a `Directory.*.props` file, a
> NuGet dependency, or the pagination generator.

The `MGremy.*` NuGet packages live in `packages/dotnet`. Nx drives them through the official
[`@nx/dotnet`](https://nx.dev/docs/technologies/dotnet/introduction) plugin: it reads the `.csproj`
files with MSBuild and infers the projects, their dependencies and their targets. The only
`project.json` files are the ones of the published packages, holding their release configuration
([release](ci-and-release.md#net-version-actions)).

## Layout

```
MGremy.slnx                              Solution (Rider opens it): folders Packages, Tests, Sandbox
global.json                              .NET SDK 11.0.100 (latestFeature), Microsoft.Testing.Platform runner
packages/dotnet/
├── Directory.Build.props                Shared settings: net11.0, nullable, XML docs, version, package metadata, Nx tags
├── Directory.Packages.props             Central package management: every NuGet version
├── MGremy.Specifications/               NuGet MGremy.Specifications: composable specifications (expression trees)
├── MGremy.Pagination/                   Runtime types of the generator (namespace MGremy.Pagination), not packed alone
├── MGremy.Pagination.Generator/         NuGet MGremy.Pagination.Generator: Roslyn source generator (netstandard2.0)
├── MGremy.Platform.Abstractions/        NuGet MGremy.Platform.Abstractions: contracts of the platform (modules, services, actors, messaging, cache...)
└── tests/
    ├── Directory.Build.props            Test settings: not packable, no XML docs, xUnit v3 stack for *.Tests
    ├── testconfig.json                  coverlet.MTP settings (Cobertura)
    ├── MGremy.Tests.Shared/             Test infrastructure: categories, conventions, PostgreSQL container, database
    ├── MGremy.Platform.Abstractions.Tests/
    ├── MGremy.Specifications.Tests/
    └── MGremy.Pagination.Generator.Tests/
```

The `@nx/dotnet` plugin entry of `nx.json` is scoped with `include` to `packages/dotnet/**` and
`apps/sandbox-back/**`: .NET projects elsewhere are not seen by Nx.

## Sandbox

`apps/sandbox-back` is a minimal backend for local development, tried together with
`apps/sandbox-front` (`pnpm exec nx serve sandbox-front`, port 4300):

```
apps/sandbox-back/
├── Directory.Build.props      net11.0, not packable, NxTag dotnet + sandbox (no XML docs enforced)
├── Directory.Packages.props   Central package management of the sandbox (Aspire.Hosting.AppHost)
├── Sandbox.Api/               ASP.NET Core minimal API, GET /health; references the packages
└── Sandbox.AppHost/           Aspire AppHost (Aspire.AppHost.Sdk 17) starting Sandbox.Api
```

It was written by hand (no .NET template exists yet), see [sandboxes](sandboxes.md).

`Sandbox.Api` references `MGremy.Specifications`, `MGremy.Pagination` and, as an analyzer
(`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`), `MGremy.Pagination.Generator`.

```bash
dotnet run --project apps/sandbox-back/Sandbox.AppHost                          # Aspire dashboard
dotnet run --project apps/sandbox-back/Sandbox.Api --urls http://localhost:5199 # API alone
```

The AppHost never launches the front: front and back are two separate processes (never add
`AddNpmApp`, `AddJavaScriptApp` or `AddViteApp`). The sandboxes are not in the Nx release, not in
Codecov and not in the documentation. They are in the solution (folder `/Sandbox/`) and in Nx
(`Sandbox.Api`, `Sandbox.AppHost`: `build`, `clean`, `watch`).

## Commands

Restore once (and after any change of a `.csproj` or of a `Directory.*.props`) before running Nx:
the inferred targets run `dotnet build --no-restore` and `dotnet test --no-restore`.

```bash
dotnet restore MGremy.slnx
pnpm exec nx show projects
pnpm exec nx run-many -t build test pack -p 'MGremy.*'
pnpm exec nx test MGremy.Pagination.Generator.Tests
```

| Nx project                           | Targets                                            |
| ------------------------------------ | -------------------------------------------------- |
| `MGremy.Specifications`              | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Pagination`                  | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Pagination.Generator`        | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Abstractions`       | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Tests.Shared`                | `build`, `build:release`, `pack`, `clean`, `watch` |
| `MGremy.Platform.Abstractions.Tests` | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Specifications.Tests`        | `build`, `build:release`, `test`, `clean`, `watch` |
| `MGremy.Pagination.Generator.Tests`  | `build`, `build:release`, `test`, `clean`, `watch` |

`pack` builds in Release and writes the `.nupkg` files to `dist/packages/dotnet`
(`PackageOutputPath`). Only the published packages produce one: the other projects are
`IsPackable=false`, so their `pack` does nothing. They are released with the npm packages, with the
same version ([release](ci-and-release.md#release)).

The tests can also run without Nx, like in any .NET repository:

```bash
dotnet test --solution MGremy.slnx                            # every test (Docker required)
dotnet test --solution MGremy.slnx --filter-trait "Category=Unit"   # unit tests only, no Docker
dotnet test --solution MGremy.slnx --coverlet                 # with Cobertura coverage
```

Through Nx, the `test` target always collects the coverage, into
`coverage/packages/dotnet/<test project>/` (target options of the `@nx/dotnet` entry of `nx.json`,
see [tests](tests.md#coverage)). Those args assume a test project in `packages/dotnet/tests/`.

## Conventions

- **Settings**: `packages/dotnet/Directory.Build.props` holds every shared setting. A `.csproj` only
  declares what is specific to it (package id, description, tags, references). Project names,
  assembly names and root namespaces are `MGremy.<Name>`.
- **Versions**: central package management (`Directory.Packages.props`). A `PackageReference` never
  carries a `Version`; add a `PackageVersion` instead.
- **Package version**: a single `<Version>` in `Directory.Build.props`, the same as the npm packages
  (`packages/angular/*/package.json`). `nx release` bumps both: never change it by hand.
- **XML docs**: every public API has an XML doc comment (`CS1591` is an error in the packages). It
  says what the API does (purpose, parameters, return value, exceptions), never how it is
  implemented. Test projects are exempt.
- **Nx tags**: `NxTag` items of `Directory.Build.props` give every .NET project the `dotnet` and
  `scope:dotnet` tags (a `dotnet` project only depends on `dotnet` projects, `eslint.config.mjs`).
- **Code**: file-scoped namespaces matching the folder, `sealed` classes unless designed for
  inheritance, explicit constructors with `private readonly` fields, C# 14 `extension` blocks for
  new extension methods.

## Tests

The conventions are the ones of the `MyApp` backend template:

- xUnit v3 on Microsoft.Testing.Platform, Shouldly, NSubstitute, Testcontainers (PostgreSQL),
  Respawn, coverlet.MTP. `tests/Directory.Build.props` gives every `*.Tests` project these packages,
  the reference to `MGremy.Tests.Shared` and the global usings.
- One `public sealed partial class <Class>Tests` per tested class, one file per kind
  (`<Class>.Unit.cs`, `<Class>.Integration.cs`), each holding a nested `Unit` / `Integration` class
  with `[Trait(TestCategory.Name, TestCategory.Xxx)]`. The convention test of each project
  (`Conventions/TestConvention.Unit.cs`) enforces it.
- Names: `Method_Context_ExpectedResult`. Pass `TestContext.Current.CancellationToken` to async
  calls.
- Integration tests run on a PostgreSQL container (`ContainersFixture`, started lazily: a
  `Category=Unit` run needs no Docker) and join the `Database` collection.
- A test asserts the expected behaviour and is never skipped.

## Pagination generator

`MGremy.Pagination.Generator` generates filtering, sorting and paging for the entities marked with
`[PaginationHandlerFor<TEntity>]`. It is neutral: it knows no namespace of the consumer.

| What                                                                                     | Where                                                    |
| ---------------------------------------------------------------------------------------- | -------------------------------------------------------- |
| `[PaginationHandlerFor<TEntity>]` (internal, generated in the consumer)                  | namespace `MGremy.Pagination`                            |
| `PaginationRequest`, `FilterRequest`, `SortRequest`, `InvalidPaginationRequestException` | `MGremy.Pagination.dll`, in `lib/net11.0` of the package |
| `{Entity}PaginationExtensions.ProcessPaginationRequest(...)` (public)                    | namespace of each class carrying the attribute           |
| `{Entity}FilterBuilder`, `FilterExpressionHelper` (internal)                             | namespace `MGremy.Pagination.Generated.Filtering`        |

Navigations are followed into classes of the assembly of the root entity only. The generated code
calls EF Core (`CountAsync`): the consumer references EF Core.

The runtime types are a real assembly rather than generated source so that they can be shared: a
contracts project can expose `PaginationRequest` while another project runs the generator. For the
same reason the package is not a `DevelopmentDependency`: a development dependency is restored
without its compile assets and is not declared as a dependency of a consuming package.

```csharp
using MGremy.Pagination;

[PaginationHandlerFor<User>]
public sealed class UserGet(AppDbContext db)
{
    public Task<List<User>> ExecuteAsync(PaginationRequest request, CancellationToken ct) =>
        db.Users.ProcessPaginationRequest(request, out _).ToListAsync(ct);
}
```

The package holds `analyzers/dotnet/cs/MGremy.Pagination.Generator.dll` (no Roslyn dependency) and
`lib/net11.0/MGremy.Pagination.dll` with its XML docs. Check it with
`unzip -l dist/packages/dotnet/MGremy.Pagination.Generator.<version>.nupkg`.

Diagnostics: `PAG001` (two properties with the same normalized name), `PAG002` (extensions class
suffixed), tracked in `AnalyzerReleases.*.md`. To read the generated code, build the consumer with
`-p:EmitCompilerGeneratedFiles=true` and look under its `obj/<configuration>/<tfm>/generated/`.

## Platform packages

`MGremy.Platform.Abstractions` holds the contracts shared by the modules of a modular monolith and
by the hosts that compose them, and no logic: no ASP.NET Core, no EF Core, no messaging or caching
library, only `Microsoft.Extensions.DependencyInjection.Abstractions`. One folder per concern, the
folder being the namespace:

| Namespace                                | Content                                                                    |
| ---------------------------------------- | -------------------------------------------------------------------------- |
| `MGremy.Platform.Abstractions.Modules`   | `IModuleDefinition`, `ModuleStatus`, `IModuleState`, `IOptionalService<T>` |
| `MGremy.Platform.Abstractions.Services`  | `IServiceAsync`, `ServiceResponse`, `ServiceErrorResponse` and its errors  |
| `MGremy.Platform.Abstractions.Errors`    | `PlatformErrors`: stable snake_case codes shared by every module           |
| `MGremy.Platform.Abstractions.Actors`    | `Actor` (user, system, anonymous), `ICurrentActor`                         |
| `MGremy.Platform.Abstractions.Messaging` | `IMessageBus`, `IMessageHandler<T>`, `IConsumersBuilder`                   |
| `MGremy.Platform.Abstractions.Realtime`  | `IRealtimeSignal`                                                          |
| `MGremy.Platform.Abstractions.Caching`   | `ICacheService`, `CacheResult<T>`                                          |
| `MGremy.Platform.Abstractions.Storage`   | `IFileStorageService`                                                      |

Implementations live in other packages, chosen by each host.

## Adding a package

1. Create `packages/dotnet/MGremy.<Name>/MGremy.<Name>.csproj` with only its `PackageId`,
   `Description` and `PackageTags` (everything else comes from `Directory.Build.props`).
2. Create `packages/dotnet/tests/MGremy.<Name>.Tests/MGremy.<Name>.Tests.csproj` referencing it,
   with `Conventions/TestConvention.Unit.cs`.
3. Add both to `MGremy.slnx` (folders `/Packages/` and `/Tests/`), and any new NuGet version to
   `Directory.Packages.props`.
4. To publish it, add a `project.json` like the one of `MGremy.Specifications` (release
   configuration) and its name to `release.projects` (`nx.json`) and to the `pack` step of
   `publish.yml`.
5. `dotnet restore MGremy.slnx`, then `pnpm exec nx run-many -t build test pack -p 'MGremy.*'`.

## Pitfalls

- A target failing with `NETSDK1004` (assets file not found) means the restore was not run: run
  `dotnet restore MGremy.slnx`.
- A `.csproj` outside `packages/dotnet` (or `apps/sandbox-back`) is not an Nx project: widen the
  `include` of the plugin in `nx.json`.
- A `PackageReference` with a `Version` fails the restore (central package management).
