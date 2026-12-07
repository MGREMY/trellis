# trellis

Nx monorepo of the `@mgremy/*` Angular libraries (npm), of the `MGremy.*` .NET packages (NuGet) and
of their documentation site ([doc.mgremy.xyz](https://doc.mgremy.xyz)). Nx is only used here:
applications get regular npm and NuGet packages.

The libraries give an Angular application its foundations (configuration, BFF authentication, theme,
translation...) and a set of styled, accessible components built on the headless
[ng-primitives](https://angularprimitives.com). The `@mgremy/plugin` Nx generators create a
workspace and an application already wired with them, made to run behind the .NET backend template
[my-app_back](https://github.com/MGREMY/my-app_back).

Architecture, conventions and step-by-step recipes (adding a component, a recipe, an entry point, a
service...) are documented in [AGENTS.md](AGENTS.md) and, topic by topic, in
[`docs/archi/`](docs/archi).

## Packages

| Package                          | Content                                                                                                                                               |
| -------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| `@mgremy/core`                   | Factories (config, BFF auth, authorization, error handling, pagination), guards, storage, theme, translation, pipes, resolvers, validators, utilities |
| `@mgremy/styles`                 | Style recipes ([cva](https://cva.style)) of the components and their precompiled CSS                                                                  |
| `@mgremy/ng-primitives`          | Styled components on ng-primitives: `mg*` directives, one entry point per component                                                                   |
| `@mgremy/ng-primitives-extended` | Components ng-primitives does not provide                                                                                                             |
| `@mgremy/plugin`                 | Nx preset and Angular application generator                                                                                                           |

| NuGet package                        | Content                                                                                                    |
| ------------------------------------ | ---------------------------------------------------------------------------------------------------------- |
| `MGremy.Specifications`              | Composable specifications on expression trees                                                              |
| `MGremy.Pagination.Generator`        | Source generator for filtering, sorting and paging EF Core queries, with its request models                |
| `MGremy.Platform.Abstractions`       | Contracts of a modular monolith: modules, service responses and errors, actors, messaging, cache           |
| `MGremy.Platform`                    | Composes the modules of a modular monolith in a host: activation by configuration, startup checks, schemas |
| `MGremy.Platform.AspNetCore`         | Serves the modules over HTTP: routes, API versions, OpenAPI, permissions, problem details                  |
| `MGremy.Platform.Caching`            | One cache per module on FusionCache: memory, Redis and a backplane                                         |
| `MGremy.Platform.Storage`            | File storage on the local disk                                                                             |
| `MGremy.Platform.Realtime.Redis`     | Realtime signals on Redis publish/subscribe                                                                |
| `MGremy.Platform.Scheduling.Quartz`  | Sends the scheduled commands of the modules, on Quartz.NET and PostgreSQL                                  |
| `MGremy.Platform.Messaging.Brighter` | Message bus and consumers on Brighter: PostgreSQL outbox and inbox, RabbitMQ                               |

The npm and NuGet packages are released together and always share the same version, independent from
the ones of Angular and .NET ([compatibility](docs/archi/ci-and-release.md#compatibility)).

## Tech stack

- **Framework**: Angular 22 (standalone, signals, zoneless)
- **Headless components**: ng-primitives
- **Styles**: Tailwind CSS 4 (classes prefixed `mg`, compiled once in `@mgremy/styles`), cva recipes
- **.NET**: .NET 11, Roslyn source generator, EF Core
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
provided in `app.config.ts`. The storage and the theme are registered by their `provide*Config()`
function and injected through their token (`STORAGE_SERVICE`, `THEME_SERVICE`).

### A new application

```bash
npx create-nx-workspace --preset=@mgremy/plugin
nx g @mgremy/plugin:app
```

The generated application uses every library, a runtime configuration, translations, a Docker image
and the GitHub workflows. The templates are opinionated: they expect the BFF gateway of
[my-app_back](https://github.com/MGREMY/my-app_back) in front of the application (served under
`/app/`).

## Prerequisites

- Node 22 (see `.nvmrc`)
- pnpm, at the version of `packageManager` in `package.json` (`corepack enable`)
- .NET SDK 11 (see `global.json`)
- Docker, for the .NET integration tests (PostgreSQL) and the image of the documentation site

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

### Run the sandboxes

```bash
pnpm exec nx serve sandbox-front                        # alone, simulated backend: http://localhost:4300/app/
```

With the real backend (Docker required), in two terminals, then open http://localhost:5299/app/:

```bash
dotnet run --project apps/sandbox-back/Sandbox.AppHost  # Aspire dashboard
pnpm exec nx serve sandbox-front -c gateway
```

They use the packages from their sources. The front and the back are two separate processes. To try
the generators and the migrations, use the local npm registry instead: see
[docs/archi/sandboxes.md](docs/archi/sandboxes.md).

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
are in [docs/archi/tests.md](docs/archi/tests.md).

### Continuous integration

`.github/workflows/pull_request.yml` runs on every pull request and every push to `main`: it checks
the formatting and the dependency rules, then lints and builds the affected projects, tests every
project of each affected stack (Angular, .NET) with coverage, and uploads the `coverage` artifact.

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

See [docs/archi/ci-and-release.md](docs/archi/ci-and-release.md#trying-the-packages-locally).

## Project structure

```
packages/
├── angular/
│   ├── core/                    @mgremy/core
│   ├── styles/                  @mgremy/styles: recipes (src/lib) and library CSS (src/styles.css)
│   ├── ng-primitives/           @mgremy/ng-primitives: one folder per entry point (button, dialog...)
│   ├── ng-primitives-extended/  @mgremy/ng-primitives-extended
│   └── plugin/                  @mgremy/plugin: preset and app generators, with their templates
└── dotnet/
    ├── MGremy.Specifications/
    ├── MGremy.Pagination.Generator/
    ├── MGremy.Platform.Abstractions/
    ├── MGremy.Platform/
    ├── MGremy.Platform.AspNetCore/
    ├── MGremy.Platform.Caching/
    ├── MGremy.Platform.Storage/
    ├── MGremy.Platform.Realtime.Redis/
    ├── MGremy.Platform.Scheduling.Quartz/
    ├── MGremy.Platform.Messaging.Brighter/
    └── tests/                   xUnit projects and their shared infrastructure
apps/
├── documentation/           Documentation site
│   ├── src/content/         Markdown pages: documentation/ (guides), browse/ (components)
│   ├── src/playgrounds/     One playground per component
│   └── src/examples/        Additional examples
├── sandbox-front/           Angular sandbox (local development)
└── sandbox-back/            .NET sandbox: modules, hosts and Aspire AppHost (local development)
tools/
├── eslint/                  Shared ESLint config of the Angular projects
└── trellis-plugin/          Sync generator of the component metadata, .NET release version actions
MGremy.slnx                  Solution of the .NET projects
docker/documentation/        Image of the documentation site
docs/archi/                  Architecture guides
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
