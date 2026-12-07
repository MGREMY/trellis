# CI and release

> **Read this when** you change a GitHub workflow, the Codecov setup, the release or the publication
> of the packages.

## Workflows

| File                   | Trigger                               | What it does                                                                                                                                                                                                                                     |
| ---------------------- | ------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `pull_request.yml`     | Every pull request and push to `main` | Job `main`: format check, `lint:deps`, `dotnet restore`, `nx sync`, `nx affected -t lint typecheck build`, the tests of each affected stack with coverage, uploads the `coverage` artifact. Job `codecov`: opt-in, calls `reusable_codecov.yml`. |
| `reusable_codecov.yml` | `workflow_call`                       | Downloads the `coverage` artifact and uploads the Cobertura files of each stack with its flag (`angular`, `dotnet`), authenticated with OIDC.                                                                                                    |
| `publish.yml`          | A pushed tag `v*.*.*`                 | `dotnet restore`, `nx sync`, lint, test and build everything, then publishes the npm packages with provenance and the NuGet packages to nuget.org.                                                                                               |

`nrwl/nx-set-shas` gives the affected base: the base of the pull request, or on `main` the last
commit with a successful run.

Both workflows install the .NET SDK of `global.json` (`actions/setup-dotnet`, `global-json-file`)
and run `dotnet restore MGremy.slnx` before any Nx command: the inferred .NET targets run with
`--no-restore`. The .NET integration tests start PostgreSQL with Testcontainers, on the Docker of
the `ubuntu-latest` runner.

The tests run per stack (`tag:dotnet` or not): as soon as one project of a stack is affected
(`nx show projects --affected`), every test of that stack runs (`nx run-many`), so that its Codecov
flag is complete. The Angular tests run with `--coverage`; the .NET tests always collect theirs
(`--coverage` would be forwarded to `dotnet test`, which rejects it), see
[tests](tests.md#coverage).

## Conventions

- GitHub forbids sub-folders in `.github/workflows`: reusable workflows are prefixed `reusable_` and
  named `"Reusable - <Name>"`. File names are snake_case.
- Permissions: `contents: read` at workflow level. A job needing more declares it itself
  (`id-token: write` on the `codecov` job and on `publish.yml`, `actions: read` for `nx-set-shas`).
- pnpm reads its version from `packageManager`, Node from `.nvmrc`. Installs are
  `--frozen-lockfile`.
- The workflows of `packages/angular/plugin/src/generators/preset/lib/_files/add-ci` are the
  template given to the generated workspaces: keep them in line with the ones of this repository.

## Codecov

Disabled by default. To enable it:

1. link the repository on codecov.io (Codecov GitHub app);
2. set the repository variable `CODECOV_ENABLED` to `true`.

No token is stored: the upload uses OIDC. There is one flag per stack:

| Flag      | Files                                                 | Paths (`codecov.yml`) |
| --------- | ----------------------------------------------------- | --------------------- |
| `angular` | `coverage/packages/angular/**/cobertura-coverage.xml` | `packages/angular/`   |
| `dotnet`  | `coverage/packages/dotnet/**/coverage.cobertura*.xml` | `packages/dotnet/`    |

Codecov carries a flag forward (`carryforward`) only when it is not uploaded at all: that is why a
pull request tests a whole stack or none of it. The sandboxes produce no Cobertura file and are
never uploaded. `main` is tested on every push so that pull requests have a base to compare with.

The workflows of the plugin template (generated Angular workspaces) keep one flag per project.

## Release

The npm and NuGet packages are released together with
[Nx release](https://nx.dev/features/manage-releases) (`nx.json`), with **one version**: a single
release group, `projectsRelationship: fixed`, version computed from the Conventional Commits since
the last tag (`v<version>`), one workspace `CHANGELOG.md`.

| Released projects (`release.projects`)                                                                                                                                                                                                                                                                     | Version written to                                                              |
| ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------- |
| `core`, `styles`, `ng-primitives`, `ng-primitives-extended`, `plugin`                                                                                                                                                                                                                                      | their `package.json`, in the sources and in `dist` (default JS version actions) |
| `MGremy.Specifications`, `MGremy.Pagination.Generator`, `MGremy.Platform.Abstractions`, `MGremy.Platform`, `MGremy.Platform.AspNetCore`, `MGremy.Platform.Caching`, `MGremy.Platform.Storage`, `MGremy.Platform.Realtime.Redis`, `MGremy.Platform.Scheduling.Quartz`, `MGremy.Platform.Messaging.Brighter` | the `<Version>` of `packages/dotnet/Directory.Build.props`                      |

Never released: the sandboxes, the test projects, `MGremy.Tests.Shared` and `MGremy.Pagination` (not
packable: its assembly ships inside the `MGremy.Pagination.Generator` package).

```bash
pnpm run release
git push --follow-tags
```

`pnpm run release` (`nx release --skip-publish`) builds every project, bumps the versions (the
`package.json` of the packages in the sources and in `dist`, their `@mgremy/*` peer ranges, and the
`<Version>` of `packages/dotnet/Directory.Build.props`), writes the changelog, commits and tags
`v<version>`. Pushing the tag starts `publish.yml`. Check a release first with
`pnpm exec nx release --dry-run --skip-publish`: every project must show the same new version.

### .NET version actions

Nx release has no .NET implementation: `tools/trellis-plugin/src/release/dotnet-version-actions.ts`
(`DotnetVersionActions`, tested by its spec) reads and writes the `<Version>` of the nearest
`Directory.Build.props` above the project. It is wired per project, in the `project.json` next to
each packable `.csproj` (`release.version.versionActions`, with `currentVersionResolver: git-tag`
and the `disk` fallback of the npm packages): project-level version actions keep the npm and NuGet
packages in the same fixed group, hence the same version. These `project.json` files only hold the
release configuration; `@nx/dotnet` still infers the targets. A new NuGet package needs the same
`project.json` and its name in `release.projects`.

Nx loads the TypeScript file directly. Node first tries to strip its types natively and logs "Failed
to load the ES module" before Nx falls back to swc: the warning is harmless.

### Publication

`publish.yml` publishes:

- **npm**: `nx run-many -t nx-release-publish --all` with provenance (`NPM_TOKEN` secret). A
  prerelease (`v1.2.3-beta.1`) is published under the `next` dist-tag, never `latest`.
- **NuGet**:
  `nx run-many -t pack -p MGremy.Specifications,MGremy.Pagination.Generator,MGremy.Platform.Abstractions,MGremy.Platform,MGremy.Platform.AspNetCore,MGremy.Platform.Caching,MGremy.Platform.Storage,MGremy.Platform.Realtime.Redis,MGremy.Platform.Scheduling.Quartz,MGremy.Platform.Messaging.Brighter`
  writes the `.nupkg` files to `dist/packages/dotnet`, then
  `dotnet nuget push "dist/packages/dotnet/*.nupkg" --skip-duplicate` sends them to nuget.org with
  the `NUGET_API_KEY` secret (an API key of the nuget.org account, scoped to push `MGremy.*`; set it
  in the repository secrets). A prerelease version is a NuGet prerelease.

Never publish from a local machine.

## Compatibility

Keep these tables up to date at each release that changes a supported version. They describe what
the packages are built and tested with, read from the repository:

| MGremy | Angular                 | Nx                      | Node                                         | ng-primitives |
| ------ | ----------------------- | ----------------------- | -------------------------------------------- | ------------- |
| 0.25.x | 22 (`peerDependencies`) | 24.1 (`@mgremy/plugin`) | 22.22+, 24.15+, 26+ (`engines`, `.nvmrc` 22) | ^0.131.2      |

| MGremy | .NET (target framework, SDK)                      | EF Core                                                   | Aspire                                      |
| ------ | ------------------------------------------------- | --------------------------------------------------------- | ------------------------------------------- |
| 0.25.x | net11.0 (generator: netstandard2.0), SDK 11.0.100 | 11 (the generated code calls EF Core; tested with 11.0.0) | 17 (sandbox only, no package depends on it) |

Sources: `packages/angular/*/package.json`, root `package.json` (`engines`), `.nvmrc`,
`global.json`, `packages/dotnet/Directory.Build.props`, `packages/dotnet/Directory.Packages.props`,
`apps/sandbox-back/Directory.Packages.props`. The documentation site has no installation or .NET
page yet: when one is added, move these tables there.

## Trying the packages locally

The root project has a Verdaccio registry (`.verdaccio/config.yml`, storage in
`tmp/local-registry`):

```bash
pnpm exec nx run @mgremy/trellis:local-registry
pnpm exec nx run-many -t build --all
pnpm exec nx release version <version> --dry-run=false --git-commit=false --git-tag=false
pnpm exec nx run-many -t nx-release-publish --all --registry=http://localhost:4873
```

Then create a workspace with `--registry=http://localhost:4873`
(`npx create-nx-workspace --preset=@mgremy/plugin`). Revert the version bump afterwards.

The registry only serves npm packages. For the NuGet ones, `dist/packages/dotnet` is the local
source: run `pnpm exec nx run-many -t pack -p 'MGremy.*'`, then add the folder to the `nuget.config`
of a test project. What to try where: [sandboxes](sandboxes.md#what-to-try-where).

## Docker

`docker/documentation/` builds the image of the documentation site: it runs `nx sync` and the
production build, then an unprivileged nginx (port 8080) serves `dist/apps/documentation/browser` as
a single page application, with its security headers and the runtime configuration script.
