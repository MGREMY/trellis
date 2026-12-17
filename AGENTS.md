# AGENTS.md

Guide for anyone working on this repository, human or AI agent. This file holds what applies to
every task: the stack, the commands, the architecture and the conventions. The detailed recipes live
in [`docs/archi/`](docs/archi), split in three parts: `common/` for what the back and the front
share, `back/` for the .NET packages, `front/` for the Angular libraries. Read the file matching
your task before starting (see [Documentation](#documentation)).

When in doubt, follow the existing code: consistency with what is already there wins over personal
preference.

## Overview

Nx monorepo publishing the `@mgremy/*` Angular libraries to npm and the `MGremy.*` .NET packages to
NuGet, with their documentation site. Both sides serve the same modular applications: a module has
the same id on the back and on the front ([modules](docs/archi/common/modules.md)).

| Concern       | Technology                                                                                       |
| ------------- | ------------------------------------------------------------------------------------------------ |
| Monorepo      | Nx 24, pnpm 11 (`packageManager`), Node 22 (`.nvmrc`)                                            |
| Framework     | Angular 22: standalone, signals, zoneless, `OnPush`                                              |
| Headless UI   | [ng-primitives](https://angularprimitives.com)                                                   |
| Styles        | Tailwind 4 (prefix `mg`, precompiled), [cva](https://cva.style) recipes                          |
| Packaging     | ng-packagr (`@nx/angular:package`), secondary entry points                                       |
| Tests         | Vitest with `@analogjs/vitest-angular` (jsdom), coverage v8 (Cobertura)                          |
| Documentation | AnalogJS (static, markdown content), Shiki                                                       |
| Quality       | ESLint (Nx flat config, angular-eslint), Prettier, dependency-cruiser, commitlint                |
| Release       | Nx release (one version for npm and NuGet, conventional commits), npm with provenance, nuget.org |
| .NET          | .NET 11, C# 15 (`global.json`), `@nx/dotnet`, central package management, NuGet                  |
| .NET engines  | EF Core (PostgreSQL), FusionCache, Redis, RabbitMQ, Quartz.NET, S3, the local disk               |
| .NET tests    | xUnit v3 on Microsoft.Testing.Platform, Shouldly, NSubstitute, Testcontainers                    |

## Commands

Run every command from the repository root.

```bash
pnpm install
dotnet restore MGremy.slnx
pnpm exec nx sync
```

The .NET projects are inferred by `@nx/dotnet` and their targets run without restore: run
`dotnet restore MGremy.slnx` before Nx, and again after changing a `.csproj` or a
`Directory.*.props` (see [back overview](docs/archi/back/overview.md#commands)). Rider opens
`MGremy.slnx`.

Lint, typecheck, test, build (one project with `nx run <project>:<target>`, the affected ones with
`nx affected -t ...`):

```bash
pnpm exec nx run-many -t lint typecheck test build --all
pnpm exec nx run-many -t test --coverage --exclude='tag:dotnet'
pnpm run format:check
pnpm run lint:deps
pnpm exec nx run-many -t build test pack -p 'MGremy.*'
```

The .NET tests always collect their coverage into `coverage/packages/dotnet/` (see
[back tests](docs/archi/back/tests.md#coverage)); their integration tests need Docker.

Release (one version for the npm and NuGet packages, see
[release](docs/archi/common/ci-and-release.md#release)); check it with a dry run first:

```bash
pnpm exec nx release --dry-run --skip-publish
pnpm run release
```

Documentation site (http://localhost:4200):

```bash
pnpm exec nx serve documentation
```

Local npm registry (Verdaccio, port 4873) to try the packages or the plugin before a release, see
[release](docs/archi/common/ci-and-release.md#trying-the-packages-locally):

```bash
pnpm exec nx run @mgremy/trellis:local-registry
```

## Architecture

### Projects

```
packages/                        Released together with one version (npm and NuGet)
├── angular/
│   ├── core/                    @mgremy/core: factories, guards, services, pipes, resolvers, validators, utils, modules
│   ├── styles/                  @mgremy/styles: cva recipes + precompiled CSS (styles.css)
│   ├── ng-primitives/           @mgremy/ng-primitives: mg* directives on ng-primitives, one entry point per component
│   ├── ng-primitives-extended/  @mgremy/ng-primitives-extended: loader, navbar, table
│   └── plugin/                  @mgremy/plugin: Nx preset and Angular application generators
└── dotnet/                      Published to NuGet (MGremy.slnx, see docs/archi/back/overview.md)
    ├── MGremy.Specifications/   Composable specifications (expression trees)
    ├── Platform/                The modules, and what they use: one folder per domain
    │   ├── MGremy.Platform.Abstractions/   Contracts: modules, actors, use cases, startup checks
    │   ├── MGremy.Platform/                Composition of the modules in any host
    │   ├── MGremy.Platform.AspNetCore/     The modules over HTTP: routes, versions, OpenAPI, permissions, problems
    │   ├── MGremy.Platform.EntityFrameworkCore/             Refuses to start with pending migrations
    │   ├── MGremy.Platform.AspNetCore.EntityFrameworkCore/  409 on a concurrency conflict
    │   ├── Caching/             Abstractions, FusionCache, FusionCache.Redis
    │   ├── Storage/             Abstractions, Local, S3
    │   ├── Realtime/            Abstractions, Redis
    │   ├── Scheduling/          Abstractions, Quartz
    │   └── Messaging/           Abstractions, Messaging (bus, outbox, consumers), Storage.EntityFrameworkCore, Transport.RabbitMq
    └── tests/                   Mirrors the sources: xUnit v3 test projects, MGremy.Tests.Shared, test modules
apps/
└── documentation/               Documentation site (doc.mgremy.xyz)
tools/
├── eslint/                      Shared ESLint config of the Angular projects
└── trellis-plugin/              Local Nx plugin: documentation metadata sync generator, release version actions (npm and .NET)
docker/documentation/            Image of the documentation site (nginx)
```

Every Angular library has its secondary entry points as sub-folders
(`packages/angular/ng-primitives/button`, `packages/angular/core/utils`), imported as
`@mgremy/<package>/<entry-point>` (paths in `tsconfig.base.json`).

### Dependency rules

```
documentation (app) ──► ng-primitives-extended ──► ng-primitives ──► styles
        │                       │                                      ▲
        ├──► core               └──────────────────────────────────────┘
        └──► (sync generator output in tmp/)
plugin, trellis-plugin (tooling) ──► tooling only

MGremy.Platform.<Domain>.<Engine> ──► MGremy.Platform.<Domain>.Abstractions ──► MGremy.Platform.Abstractions
MGremy.Platform.AspNetCore ──► MGremy.Platform ──► MGremy.Platform.Abstractions
MGremy.Specifications (alone)
```

- Nx tags enforce the layers (`eslint.config.mjs`): `app` → `ui`, `core`; `ui` → `ui`; `core` →
  `core`; `tooling` → `tooling`; `dotnet` → `dotnet` (`NxTag` items of
  `packages/dotnet/Directory.Build.props`).
- dependency-cruiser (`pnpm run lint:deps`) adds the folder rules: no cycle, packages and tools
  never import an app, an entry point uses another one through `@mgremy/<package>/<entry-point>`
  only (never its `src/lib`), apps never import package internals.
- The Angular packages depend on each other and on Angular, ng-primitives or cva through
  `peerDependencies` only.
- A module only knows the `*.Abstractions` packages: the host chooses the engines
  ([domains](docs/archi/back/domains.md)).

## Documentation

Read the matching file before working on a topic. They are plain Markdown, written for humans as
much as for agents.

| Read before...                                                                                   | File                                                                                                                                                                                                                         |
| ------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Common**                                                                                       |                                                                                                                                                                                                                              |
| adding or changing a module, its id, its permissions, its error codes or its activation          | [modules.md](docs/archi/common/modules.md)                                                                                                                                                                                   |
| changing a GitHub workflow, Codecov, the release or the publication                              | [ci-and-release.md](docs/archi/common/ci-and-release.md)                                                                                                                                                                     |
| **Back (.NET)**                                                                                  |                                                                                                                                                                                                                              |
| adding a .NET package, changing a `Directory.*.props`, a NuGet dependency or the solution        | [overview.md](docs/archi/back/overview.md)                                                                                                                                                                                   |
| touching `AddModules`, `IModuleBuilder`, the startup checks, the actors or `ServiceResponse`     | [platform.md](docs/archi/back/platform.md)                                                                                                                                                                                   |
| adding a domain or an engine, or registering one in a host                                       | [domains.md](docs/archi/back/domains.md)                                                                                                                                                                                     |
| touching the HTTP side: `UseModules`, permissions, validation, problems, API versions            | [aspnetcore.md](docs/archi/back/aspnetcore.md)                                                                                                                                                                               |
| touching the EF Core packages: pending migrations, concurrency conflicts                         | [data.md](docs/archi/back/data.md)                                                                                                                                                                                           |
| using or changing the cache, the file storage, the realtime signals, the schedules or messages   | [caching.md](docs/archi/back/caching.md), [storage.md](docs/archi/back/storage.md), [realtime.md](docs/archi/back/realtime.md), [scheduling.md](docs/archi/back/scheduling.md), [messaging.md](docs/archi/back/messaging.md) |
| changing the `dotnet new` templates, or trying them before a release                             | [templates.md](docs/archi/back/templates.md)                                                                                                                                                                                 |
| writing a .NET test, adding a test project or a container fixture                                | [tests.md](docs/archi/back/tests.md)                                                                                                                                                                                         |
| **Front (Angular)**                                                                              |                                                                                                                                                                                                                              |
| adding a package or an entry point, changing a `package.json`, `ng-package.json` or a peer dep   | [libraries.md](docs/archi/front/libraries.md)                                                                                                                                                                                |
| writing or changing a style recipe, the library CSS, the dark mode or an animation               | [styles.md](docs/archi/front/styles.md)                                                                                                                                                                                      |
| choosing a color or a shade, adding a variant, changing the colors                               | [palette.md](docs/archi/front/palette.md)                                                                                                                                                                                    |
| adding or changing an `mg*` directive, its config, its inputs or a component part                | [components.md](docs/archi/front/components.md)                                                                                                                                                                              |
| touching the config, the HTTP errors, a service, a pipe or another entry point of `@mgremy/core` | [core.md](docs/archi/front/core.md)                                                                                                                                                                                          |
| touching `@mgremy/core/auth`: authentication, BFF, authorization, guards                         | [auth.md](docs/archi/front/auth.md)                                                                                                                                                                                          |
| touching `@mgremy/core/modules`: activation, routes, navigation, slots, search, notifications    | [modules.md](docs/archi/front/modules.md)                                                                                                                                                                                    |
| changing the preset or the application generator, or their templates                             | [plugin.md](docs/archi/front/plugin.md)                                                                                                                                                                                      |
| working on the documentation site, its pages, the playgrounds or the metadata generator          | [documentation.md](docs/archi/front/documentation.md)                                                                                                                                                                        |
| writing an Angular test, changing the test setup or the coverage                                 | [tests.md](docs/archi/front/tests.md)                                                                                                                                                                                        |

The [documentation site](apps/documentation/src/content) is the user-facing documentation
(installation, usage of each library, component pages).

## Code conventions

Everywhere:

- Comments explain why, not what. Every public API has a doc comment (JSDoc, XML doc) saying what it
  does, never how: the documentation site reads the JSDoc, and `CS1591` is an error in the .NET
  packages.
- The simplest code that does the job, readable before clever. No speculative option or layer.
- Errors are stable codes with parameters, never translated messages
  ([modules](docs/archi/common/modules.md#errors)).

Back (.NET):

- File-scoped namespaces matching the folder, 4-space indentation, nullable reference types.
- Classes are `sealed` unless designed for inheritance; explicit constructors with
  `private readonly` fields.
- Extension methods use the C# 14 `extension` blocks, in `Extensions/Extensions.cs` of the folder
  they extend. Constants are grouped in a `<Name>Constants` class, option classes are suffixed
  `Option`.
- An `*.Abstractions` package holds the contracts and what declares them (registration without an
  engine); the engines live in their own packages ([domains](docs/archi/back/domains.md)).
- No reflection in the packages: what a host uses is declared, not discovered.
- A wrong setting stops the start: options are validated with `ValidateOnStart`, and what depends on
  several registrations or on an outside resource is an `IStartupCheck`
  ([platform](docs/archi/back/platform.md)).

Front (Angular):

- Standalone components and directives only, `ChangeDetectionStrategy.OnPush`, `inject()` over
  constructor injection, signal APIs (`input()`, `output()`, `model()`, `computed()`), no decorators
  `@Input` / `@Output`.
- Templates use the control flow (`@if`, `@for`, `@switch`), never the structural directives of
  `CommonModule`.
- Library selectors and classes are prefixed `mg` (`mgButton`, `MgButton`), the documentation app
  uses `app`.
- Members exposed to the template only are `protected`. Private members (fields and methods) are
  `private` and always prefixed with `_`: `private readonly _router = inject(Router)`.
- Prettier formats everything (100 columns, single quotes, one attribute per line, sorted imports
  and Tailwind classes): run `pnpm run format` instead of formatting by hand.
- Imports are grouped by the Prettier plugin: relative, then `@mgremy/*` and `ng-primitives/*`, then
  icons and translation, then the other packages, then Node built-ins.

## Tests

The essentials, always applicable. Details and recipes are in the tests file of each side
([back](docs/archi/back/tests.md), [front](docs/archi/front/tests.md)).

- Test our code, not the frameworks: behaviour, not implementation.
- A test asserts the expected behaviour, never the current one, and is never skipped: a failing test
  means the code must be fixed, not the test.

Back (.NET):

- `tests/` mirrors the sources, folders included. All the tests of a class stay together: one
  `public sealed partial class <Class>Tests`, one file per kind (`<Class>.Unit.cs`,
  `.Integration.cs`, `.Functional.cs`) holding a nested `Unit` / `Integration` / `Functional` class
  with its `[Trait(TestCategory.Name, TestCategory.Xxx)]`. The convention test of each project
  enforces it.
- Names: `Method_Context_ExpectedResult`. Pass `TestContext.Current.CancellationToken` to async
  calls.
- Integration tests run on real engines in containers, started lazily: a `Category=Unit` run needs
  no Docker. Each test has its own database, virtual host or bucket.

Front (Angular):

- Specs sit next to the file they test (`mg-button.spec.ts`), with Vitest globals (`describe`, `it`,
  `expect`).
- Directives are tested through a small host component rendering them, never by instantiating the
  class.
- Test the classes of the recipe, the inherited variant, the config, the forwarded inputs, not
  ng-primitives or Angular.

## Git

- Commit messages follow Conventional Commits (commitlint): `feat:`, `fix:`, `refactor:`, `perf:`,
  `chore:`, `docs:`, `test:`. They drive the version bump and the changelog of the release.
- The scope is the side of the repository: `dotnet` or `angular` (`feat(dotnet): ...`), or none. Nx
  release matches a scope against the project names, word by word: a scope naming several released
  projects, such as `platform` or `messaging`, stops the release
  ([release](docs/archi/common/ci-and-release.md#commit-scopes)).
- Husky runs lint-staged (ESLint and Prettier on the staged files) before each commit.
- Work on a branch, merge into `main` through a pull request. The CI checks the format, the
  dependency rules, and lints, builds and tests the affected projects (see
  [ci-and-release.md](docs/archi/common/ci-and-release.md)).

## Known pitfalls

- The documentation build needs `nx sync` first: the metadata of the components is generated in
  `tmp/` by a sync generator
  ([documentation](docs/archi/front/documentation.md#metadata-generator)).
- Adding, moving or deleting a markdown page is not seen by a running documentation server: stop it,
  delete `node_modules/.vite` and `apps/documentation/node_modules/.vite`, and start it again
  ([documentation](docs/archi/front/documentation.md#pitfalls)).
- A class missing the `mg:` prefix in a recipe is not in the library CSS: the component silently
  loses that style ([styles](docs/archi/front/styles.md#recipe-rules)).
- `ng-icon` sets its color in its own layer, which wins over ours: color an icon with
  `[--ng-icon__color:...]`, not `text-*` ([styles](docs/archi/front/styles.md#pitfalls)).
- A new entry point needs its path in `tsconfig.base.json`, or the other projects cannot import it
  ([libraries](docs/archi/front/libraries.md#adding-an-entry-point)).
- .NET targets fail with `NETSDK1004` when `dotnet restore MGremy.slnx` was not run
  ([back overview](docs/archi/back/overview.md#pitfalls)).
- `--coverage` passed to a .NET test target is forwarded to `dotnet test`, which fails on the
  unknown option: the .NET tests always collect their coverage
  ([back tests](docs/archi/back/tests.md#coverage)).
- A .NET package missing from `release.projects` is still published, but its changes do not bump the
  version; a .NET project that must not be published sets `IsPackable` to `false`
  ([release](docs/archi/common/ci-and-release.md#version-actions)).
- An ASP.NET Core host without an `ICurrentUser` answers 500 to every request: the authorization of
  the modules needs it ([aspnetcore](docs/archi/back/aspnetcore.md)).

<!-- nx configuration start-->
<!-- Leave the start & end comments to automatically receive updates. -->

## General Guidelines for working with Nx

- For navigating/exploring the workspace, invoke the `nx-workspace` skill first - it has patterns
  for querying projects, targets, and dependencies
- When running tasks (for example build, lint, test, e2e, etc.), always prefer running the task
  through `nx` (i.e. `nx run`, `nx run-many`, `nx affected`) instead of using the underlying tooling
  directly
- Prefix nx commands with the workspace's package manager (e.g., `pnpm nx build`,
  `npm exec nx test`) - avoids using globally installed CLI
- You have access to the Nx MCP server and its tools, use them to help the user
- For Nx plugin best practices, check `node_modules/@nx/<plugin>/PLUGIN.md`. Not all plugins have
  this file - proceed without it if unavailable.
- NEVER guess CLI flags - always check nx_docs or `--help` first when unsure

## Scaffolding & Generators

- For scaffolding tasks (creating apps, libs, project structure, setup), ALWAYS invoke the
  `nx-generate` skill FIRST before exploring or calling MCP tools

## When to use nx_docs

- USE for: advanced config options, unfamiliar flags, migration guides, plugin configuration, edge
  cases
- DON'T USE for: basic generator syntax (`nx g @nx/react:app`), standard commands, things you
  already know
- The `nx-generate` skill handles generator discovery internally - don't call nx_docs just to look
  up generator syntax

<!-- nx configuration end-->
