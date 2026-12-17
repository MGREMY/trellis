# CI and release

> **Read this when** you change a GitHub workflow, the Codecov setup, the release or the publication
> of the packages.

## Workflows

| File                   | Trigger                               | What it does                                                                                                                                                                                                                                                                                        |
| ---------------------- | ------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `pull_request.yml`     | Every pull request and push to `main` | Job `main`: format check, `lint:deps`, `nx sync`, `nx affected -t lint typecheck build`. Then, in parallel, jobs `test-angular` and `test-dotnet`: `nx affected -t test` on one stack, with coverage, uploads the `coverage-<stack>` artifact. Job `codecov`: opt-in, calls `reusable_codecov.yml`. |
| `reusable_codecov.yml` | `workflow_call`                       | Downloads the `coverage-*` artifacts and uploads the Cobertura files of each stack with its flag (`angular`, `dotnet`), authenticated with OIDC.                                                                                                                                                    |
| `publish.yml`          | A pushed tag `v*.*.*`                 | lint, test and build everything, then publishes to npm (with provenance) and to nuget.org in two parallel jobs.                                                                                                                                                                                     |

The code is built once, by `main`. The Nx cache (`.nx`) then goes to the two test jobs through
`actions/cache`, with `NX_CACHE_DIRECTORY` and `NX_DB_NAME`: by default the cache is out of the
workspace, and its database is named after the machine, so that another runner would not find it. A
test job that fails does not stop the other, and `codecov` waits for both and runs whatever their
result.

`nrwl/nx-set-shas` gives the affected base: the base of the pull request, or on `main` the last
commit with a successful run.

Both workflows install the .NET SDK of `global.json` (`actions/setup-dotnet`, `global-json-file`)
and run `dotnet restore MGremy.slnx` before any Nx command: the inferred .NET targets run with
`--no-restore`. The .NET integration tests start PostgreSQL with Testcontainers, on the Docker of
the `ubuntu-latest` runner.

Each test job excludes the projects of the other stack (`tag:dotnet`). The Angular tests run with
`--coverage`; the .NET tests always collect theirs (`--coverage` would be forwarded to
`dotnet test`, which rejects it), see [front tests](../front/tests.md#coverage).

## Conventions

- GitHub forbids sub-folders in `.github/workflows`: reusable workflows are prefixed `reusable_` and
  named `"Reusable - <Name>"`. File names are snake_case.
- Permissions: `contents: read` at workflow level. A job needing more declares it itself
  (`id-token: write` on the `codecov` job and on the `npm` job of `publish.yml`, `actions: read` for
  `nx-set-shas`).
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

Codecov carries a flag forward (`carryforward`) only when it is not uploaded at all. A pull request
only tests its affected projects: the coverage of a flag is then the one of these projects. `main`
is tested on every push so that pull requests have a base to compare with.

The workflows of the plugin template (generated Angular workspaces) keep one flag per project.

## Release

The npm and NuGet packages are released together with
[Nx release](https://nx.dev/features/manage-releases) (`nx.json`), with **one version**: a single
release group, `projectsRelationship: fixed`, version computed from the Conventional Commits since
the last tag (`v<version>`), one workspace `CHANGELOG.md`.

### Commit scopes

The scope of a commit is `dotnet` or `angular`, or none. It shows in bold in the changelog, and Nx
release matches it against the project names: case-insensitive, as a whole word, `.` separating the
words of a name. A scope matching no project, like these two, makes the commit count as a patch for
the projects whose files it changed (`useCommitScope`, on by default), even a breaking one. A scope
matching several projects of the release group stops `nx release` with "Ambiguous scope": `platform`
matches every `MGremy.Platform.*` package, `messaging` the four messaging ones.

| Released projects (`release.projects`)                                                                      | Version written to                                                              |
| ----------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------- |
| `core`, `styles`, `ng-primitives`, `ng-primitives-extended`, `plugin`                                       | their `package.json`, in the sources and in `dist` (JavaScript version actions) |
| `MGremy.Specifications` and every `MGremy.Platform.*` package (the list is `release.projects` of `nx.json`) | the `<Version>` of `packages/dotnet/Directory.Build.props`                      |

Never released: the test projects, `MGremy.Tests.Shared` and the test modules
(`MGremy.Platform.TestModules.*`).

```bash
pnpm run release
git push --follow-tags
```

`pnpm run release` (`nx release --skip-publish`) builds every project, bumps the versions (the
`package.json` of the packages in the sources and in `dist`, their `@mgremy/*` peer ranges, and the
`<Version>` of `packages/dotnet/Directory.Build.props`), writes the changelog, commits and tags
`v<version>`. Pushing the tag starts `publish.yml`. Check a release first with
`pnpm exec nx release --dry-run --skip-publish`: every project must show the same new version.

### Version actions

The npm and NuGet packages are in one fixed release group, so that they share one version, and a
group has a single version actions implementation. `release.version.versionActions` of `nx.json`
points to `tools/trellis-plugin/src/release/version-actions.ts` (`TrellisVersionActions`), which
gives each project the implementation of its technology:

| Projects                                   | Implementation                                                                                             |
| ------------------------------------------ | ---------------------------------------------------------------------------------------------------------- |
| tagged `dotnet` (`NxTag` of the `.csproj`) | `DotnetVersionActions`: reads and writes the `<Version>` of the nearest `Directory.Build.props` above them |
| any other                                  | the JavaScript implementation of `@nx/js`: the `package.json` of the project                               |

A new technology adds its branch and its implementation there, both tested by their spec. The
current version comes from the git tag, with the files as fallback for a first release (set by
`conventionalCommits: true`, which refuses them set again). The Angular packages only add their
`manifestRootsToUpdate` (sources and `dist`) in their `project.json`. A new NuGet package only needs
its name in `release.projects`.

Nx loads the TypeScript file directly. Node first tries to strip its types natively and logs "Failed
to load the ES module" before Nx falls back to swc: the warning is harmless.

### Publication

`publish.yml` has three jobs. `check` lints, tests and builds everything; once it passes, `npm` and
`nuget` publish in parallel, each building what it publishes. Every job runs on its own machine, so
each repeats the setup (pnpm, Node, .NET, which the Nx graph needs for the `.csproj` files, restore,
`nx sync`). When a registry fails, "Re-run failed jobs" retries that job alone.

- **npm**: `nx run-many -t nx-release-publish --all` with provenance (`NPM_TOKEN` secret,
  `id-token: write` on this job only). `nx-release-publish` depends on `build` (`targetDefaults` of
  `nx.json`), so it publishes the production build from `dist`. A prerelease (`v1.2.3-beta.1`) is
  published under the `next` dist-tag, never `latest`.
- **NuGet**: `nx run-many -t pack` builds in Release (`build:release`) and writes the `.nupkg` files
  to `dist/packages/dotnet`. `@nx/dotnet` infers `pack` on every .NET project but the test projects;
  a project with `IsPackable` set to `false`, like the test helpers, produces no package. Then
  `dotnet nuget push "dist/packages/dotnet/*.nupkg" --skip-duplicate` sends them to nuget.org with
  the `NUGET_API_KEY` secret (an API key of the nuget.org account, scoped to push `MGremy.*`; set it
  in the repository secrets). A prerelease version is a NuGet prerelease.

Never publish from a local machine.

## Compatibility

Keep these tables up to date at each release that changes a supported version. They describe what
the packages are built and tested with, read from the repository:

| MGremy | Angular                 | Nx                      | Node                                         | ng-primitives |
| ------ | ----------------------- | ----------------------- | -------------------------------------------- | ------------- |
| 0.26.x | 22 (`peerDependencies`) | 24.1 (`@mgremy/plugin`) | 22.22+, 24.15+, 26+ (`engines`, `.nvmrc` 22) | ^0.132.0      |
| 0.25.x | 22 (`peerDependencies`) | 24.1 (`@mgremy/plugin`) | 22.22+, 24.15+, 26+ (`engines`, `.nvmrc` 22) | ^0.131.2      |

| MGremy | .NET (target framework, SDK) | EF Core                                                                                 |
| ------ | ---------------------------- | --------------------------------------------------------------------------------------- |
| 0.26.x | net11.0, SDK 11.0.100        | 11 (the `*.EntityFrameworkCore` packages and the messaging storage; tested with 11.0.0) |
| 0.25.x | net11.0, SDK 11.0.100        | 11 (the `*.EntityFrameworkCore` packages and the messaging storage; tested with 11.0.0) |

Sources: `packages/angular/*/package.json`, root `package.json` (`engines`), `.nvmrc`,
`global.json`, `packages/dotnet/Directory.Build.props`, `packages/dotnet/Directory.Packages.props`.
The documentation site has no installation or .NET page yet: when one is added, move these tables
there.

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

The registry only serves npm packages. For the NuGet ones, a folder is the local source: see
[templates](../back/templates.md#running-the-template-locally), which also generates an application
with them.

## Docker

`docker/documentation/` builds the image of the documentation site: it runs `nx sync` and the
production build, then an unprivileged nginx (port 8080) serves `dist/apps/documentation/browser` as
a single page application, with its security headers and the runtime configuration script.
