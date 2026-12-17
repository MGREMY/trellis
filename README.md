# trellis

Nx monorepo of the `@mgremy/*` Angular libraries (npm), of the `MGremy.*` .NET packages (NuGet) and
of their documentation site ([doc.mgremy.xyz](https://doc.mgremy.xyz)). Nx is only used here:
applications get regular npm and NuGet packages.

The libraries give an Angular application its foundations (configuration, BFF authentication, theme,
translation...) and a set of styled, accessible components built on the headless
[ng-primitives](https://angularprimitives.com). The `@mgremy/plugin` Nx generators create a
workspace and an application already wired with them, made to run behind the .NET application of the
`MGremy.Templates` package (`dotnet new mgremy-app`).

Architecture, conventions and step-by-step recipes (adding a component, a recipe, an entry point, a
service...) are documented in [AGENTS.md](AGENTS.md) and, topic by topic, in
[`docs/archi/`](docs/archi).

## Packages

| Package                          | Content                                                                                                                                   |
| -------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| `@mgremy/core`                   | Factories (config, BFF auth, authorization, error handling), guards, storage, theme, translation, pipes, resolvers, validators, utilities |
| `@mgremy/styles`                 | Style recipes ([cva](https://cva.style)) of the components and their precompiled CSS                                                      |
| `@mgremy/ng-primitives`          | Styled components on ng-primitives: `mg*` directives, one entry point per component                                                       |
| `@mgremy/ng-primitives-extended` | Components ng-primitives does not provide                                                                                                 |
| `@mgremy/plugin`                 | Nx preset, Angular application and module generators                                                                                      |

| NuGet package                                           | Content                                                                                          |
| ------------------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| `MGremy.Specifications`                                 | Composable specifications on expression trees                                                    |
| `MGremy.Platform.Abstractions`                          | Contracts of a modular monolith: modules, use cases and their errors, actors, startup checks     |
| `MGremy.Platform`                                       | Composes the modules in any host: activation by configuration, startup checks, optional services |
| `MGremy.Platform.AspNetCore`                            | Serves the modules over HTTP: routes, API versions, OpenAPI, permissions, validation, problems   |
| `MGremy.Platform.EntityFrameworkCore`                   | Refuses to start on a database with pending migrations                                           |
| `MGremy.Platform.AspNetCore.EntityFrameworkCore`        | Answers 409 on a concurrency conflict                                                            |
| `MGremy.Platform.Caching.Abstractions`                  | One cache per module, as the modules see it                                                      |
| `MGremy.Platform.Caching.FusionCache`, `.Redis`         | The cache engine on FusionCache, with Redis as distributed cache and backplane                   |
| `MGremy.Platform.Storage.Abstractions`                  | Named file storages, the files of each module kept apart                                         |
| `MGremy.Platform.Storage.Local`, `.S3`                  | The storage engines: the local disk, an S3 bucket                                                |
| `MGremy.Platform.Realtime.Abstractions`, `.Redis`       | Short-lived signals to every instance, on Redis publish/subscribe                                |
| `MGremy.Platform.Scheduling.Abstractions`, `.Quartz`    | Tasks of the modules on a cron, run by Quartz.NET in memory or in a database                     |
| `MGremy.Platform.Messaging.Abstractions`, `Messaging`   | Messages between modules: outbox, inbox, retries, error queues                                   |
| `MGremy.Platform.Messaging.Storage.EntityFrameworkCore` | The outbox and the inbox in the `DbContext` of the application                                   |
| `MGremy.Platform.Messaging.Transport.RabbitMq`          | The messages carried by RabbitMQ                                                                 |
| `MGremy.Templates`                                      | `dotnet new` templates: the back-end application and its modules                                 |

A module only references the `*.Abstractions` packages; the host chooses the engines.

The npm and NuGet packages are released together and always share the same version, independent from
the ones of Angular and .NET ([compatibility](docs/archi/common/ci-and-release.md#compatibility)).

## Tech stack

- **Framework**: Angular 22 (standalone, signals, zoneless)
- **Headless components**: ng-primitives
- **Styles**: Tailwind CSS 4 (classes prefixed `mg`, compiled once in `@mgremy/styles`), cva recipes
- **.NET**: .NET 11, EF Core, FusionCache, Redis, RabbitMQ, Quartz.NET, S3
- **Monorepo**: Nx 24 (with `@nx/dotnet`), pnpm
- **Packaging**: ng-packagr, secondary entry points
- **Documentation**: AnalogJS (static site, Markdown pages), Shiki
- **Tests**: Vitest with `@analogjs/vitest-angular`, v8 coverage; xUnit v3, Shouldly, Testcontainers
- **Quality**: ESLint, Prettier, dependency-cruiser, commitlint, Husky

## Using the libraries

The full guide is on the [documentation site](https://doc.mgremy.xyz): installation, configuration
of every service, and a page per component with a playground and its API.

### Components

```bash
pnpm add @mgremy/ng-primitives @mgremy/styles
```

The other dependencies (Angular CDK, ng-primitives, cva) are peer dependencies, installed by pnpm
and npm. `@mgremy/styles` is listed because the application imports its CSS, and pnpm only lets an
application import its own dependencies.

Import the library CSS in the global stylesheet:

```css
@import '@mgremy/styles';
```

It is plain CSS, already compiled: Tailwind is not needed. The library does not reset the browser
styles: use the reset of your choice, or Tailwind (`@import 'tailwindcss';` before the library).

Then use the directives on your own elements:

```typescript
import { MgButton } from '@mgremy/ng-primitives/button';

@Component({
  imports: [MgButton],
  template: `<button
    mgButton
    variant="primary"
    size="sm">
    Save
  </button>`,
})
export class SaveButton {}
```

The library classes are in the `components` layer: the styles of the application, and the Tailwind
utilities, always win over them. The dark mode follows the `dark` class (set by the theme service of
`@mgremy/core`), or the system preference.

### Core

```bash
pnpm add @mgremy/core
```

The configuration, the authentication, the authorization and the error handling are created by the
application with `createConfig`, `createAuth`, `createAuthorization` and `createErrorHandling`, then
provided in `app.config.ts`. The storage and the theme are registered by `provideStorage()` and
`provideTheme()`, and injected through their token (`STORAGE_SERVICE`, `THEME_SERVICE`).

### A new application

```bash
# Back
dotnet new install MGremy.Templates
dotnet new mgremy-app -n MyWiki

# Front
npx create-nx-workspace --preset=@mgremy/plugin
nx g @mgremy/plugin:app
```

The generated application uses every library, a runtime configuration, translations, a Docker image
and the GitHub workflows. The templates are opinionated: the front expects the BFF gateway of the
back in front of it (served under `/app/`).

## Prerequisites

- Node 22 (see `.nvmrc`)
- pnpm, at the version of `packageManager` in `package.json` (`corepack enable`)
- .NET SDK 11 (see `global.json`)
- Docker, for the .NET integration tests (PostgreSQL, Redis, RabbitMQ, SeaweedFS) and the image of
  the documentation site

## Getting started

```bash
pnpm install
dotnet restore MGremy.slnx
pnpm exec nx sync
```

Restore again after changing a `.csproj` or a `Directory.*.props`: the Nx targets of the .NET
projects run without restore. Rider opens `MGremy.slnx`.

`nx sync` generates the metadata of the components (inputs, outputs, documentation) read by the
documentation site, in `tmp/`. The build of the site runs it too.

### Run the documentation site

```bash
pnpm exec nx serve documentation
```

The site listens on [http://localhost:4200](http://localhost:4200). It imports the libraries from
their sources: a change in a component or a recipe shows up without building the packages.

After adding, moving or deleting a Markdown page, stop the server, delete `node_modules/.vite` and
`apps/documentation/node_modules/.vite`, and start it again: Vite caches the list of the pages.

### Lint, test and build

```bash
pnpm exec nx run-many -t lint test build --all   # every project
pnpm exec nx affected -t lint test build         # the projects changed since main
pnpm exec nx test ng-primitives                  # one project
pnpm run format                                  # Prettier
pnpm run lint:deps                               # dependency rules
```

The Angular packages are built in `dist/packages/angular/<name>`.
`pnpm exec nx run-many -t pack -p 'MGremy.*'` writes the NuGet packages to `dist/packages/dotnet`.

## Tests

Each Angular package has its Vitest tests next to the files they test (`*.spec.ts`), run with
`@analogjs/vitest-angular` on jsdom. The .NET tests are in `packages/dotnet/tests`.

```bash
pnpm exec nx run-many -t test --coverage --exclude='tag:dotnet'   # Angular, with coverage
pnpm exec nx run-many -t test -p 'tag:dotnet'                     # .NET (Docker required)
```

Coverage reports (text summary, HTML and Cobertura) are written in `coverage/<project path>/`. The
.NET tests always collect their coverage (Cobertura, in `coverage/packages/dotnet/<test project>/`):
never pass `--coverage` to them, `dotnet test` rejects it. Conventions and recipes for writing tests
are in [front tests](docs/archi/front/tests.md) and [back tests](docs/archi/back/tests.md).

### Continuous integration

`.github/workflows/pull_request.yml` runs on every pull request and every push to `main`: it checks
the formatting and the dependency rules, then lints and builds the affected projects. In parallel,
one job per stack (Angular, .NET) tests every project of the stack when it is affected, and uploads
its coverage.

### Codecov (optional)

Coverage can be sent to [Codecov](https://codecov.io), which then comments pull requests and adds
status checks:

1. Sign in to Codecov with GitHub and activate the repository (Codecov GitHub app).
2. In the repository, set the variable `CODECOV_ENABLED` to `true` (Settings > Secrets and
   variables > Actions > Variables).

No token is needed: the upload authenticates with OIDC. Each stack is uploaded with its own flag
(`angular`, `dotnet`), and a stack a pull request does not test keeps its last coverage.

## Release

The commits follow the [Conventional Commits](https://www.conventionalcommits.org): they decide the
next version and fill the changelog.

```bash
pnpm run release
git push --follow-tags
```

The npm and NuGet packages share one version. `pnpm run release` builds every project, bumps the
version of every package (`package.json` files and the `<Version>` of
`packages/dotnet/Directory.Build.props`), writes `CHANGELOG.md`, commits and tags `v<version>`.
Pushing the tag starts `.github/workflows/publish.yml`, which checks everything again, publishes the
packages to npm with provenance and the NuGet packages to nuget.org (secret `NUGET_API_KEY`). A
prerelease (`v1.2.3-beta.1`) is published under the `next` dist-tag.

To try the packages before a release, a local npm registry (Verdaccio) is available on port `4873`:

```bash
pnpm exec nx run @mgremy/trellis:local-registry
```

See [ci-and-release.md](docs/archi/common/ci-and-release.md#trying-the-packages-locally).

## Project structure

```
packages/
├── angular/
│   ├── core/                    @mgremy/core
│   ├── styles/                  @mgremy/styles: recipes (src/lib) and library CSS (src/styles.css)
│   ├── ng-primitives/           @mgremy/ng-primitives: one folder per entry point (button, dialog...)
│   ├── ng-primitives-extended/  @mgremy/ng-primitives-extended
│   └── plugin/                  @mgremy/plugin: preset and app generators, with their templates
└── dotnet/                    MGremy.slnx, see docs/archi/back/overview.md
    ├── MGremy.Specifications/
    ├── Platform/
    │   ├── MGremy.Platform.Abstractions/, MGremy.Platform/, MGremy.Platform.AspNetCore/
    │   ├── MGremy.Platform.EntityFrameworkCore/, MGremy.Platform.AspNetCore.EntityFrameworkCore/
    │   └── Caching/ Storage/ Realtime/ Scheduling/ Messaging/   one folder per domain: contracts and engines
    └── tests/                   xUnit projects mirroring the sources, and their shared infrastructure
apps/
└── documentation/           Documentation site
    ├── src/content/         Markdown pages: documentation/ (guides), browse/ (components)
    ├── src/playgrounds/     One playground per component
    └── src/examples/        Additional examples
tools/
├── eslint/                  Shared ESLint config of the Angular projects
└── trellis-plugin/          Sync generator of the component metadata, release version actions (npm and .NET)
MGremy.slnx                  Solution of the .NET projects
docker/documentation/        Image of the documentation site
docs/archi/                  Architecture guides: common/, back/, front/
```

## Docker

The image of the documentation site listens on port `8080` (unprivileged nginx):

```bash
docker build -f docker/documentation/Dockerfile -t mgremy-documentation .
docker run -p 8080:8080 mgremy-documentation
```

The site is then on [http://localhost:8080](http://localhost:8080). At startup, `runtime-config.sh`
fills `assets/config.json` with the environment variables of the container (`APP_API_URL`,
`APP_DEFAULT_LANGUAGE`); an unset variable falls back to the build-time value.
