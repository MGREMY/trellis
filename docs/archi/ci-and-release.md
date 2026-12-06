# CI and release

> **Read this when** you change a GitHub workflow, the Codecov setup, the release or the publication
> of the packages.

## Workflows

| File                   | Trigger                               | What it does                                                                                                                                                                                                                                     |
| ---------------------- | ------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `pull_request.yml`     | Every pull request and push to `main` | Job `main`: format check, `lint:deps`, `dotnet restore`, `nx sync`, `nx affected -t lint typecheck build`, the tests of each affected stack with coverage, uploads the `coverage` artifact. Job `codecov`: opt-in, calls `reusable_codecov.yml`. |
| `reusable_codecov.yml` | `workflow_call`                       | Downloads the `coverage` artifact and uploads the Cobertura files of each stack with its flag (`angular`, `dotnet`), authenticated with OIDC.                                                                                                    |
| `publish.yml`          | A pushed tag `v*.*.*`                 | `dotnet restore`, `nx sync`, lint, test and build everything, then publishes every package to npm with provenance.                                                                                                                               |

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

The packages are released together with [Nx release](https://nx.dev/features/manage-releases)
(`nx.json`): `projectsRelationship: fixed`, version computed from the Conventional Commits since the
last tag, one workspace `CHANGELOG.md`.

```bash
pnpm run release
git push --follow-tags
```

`pnpm run release` (`nx release --skip-publish`) builds every project, bumps the versions (the
`package.json` of the packages in the sources and in `dist`, and their `@mgremy/*` peer ranges),
writes the changelog, commits and tags `v<version>`. Pushing the tag starts `publish.yml`. A
prerelease (`v1.2.3-beta.1`) is published under the `next` dist-tag, never `latest`.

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

## Docker

`docker/documentation/` builds the image of the documentation site: it runs `nx sync` and the
production build, then an unprivileged nginx (port 8080) serves `dist/apps/documentation/browser` as
a single page application, with its security headers and the runtime configuration script.
