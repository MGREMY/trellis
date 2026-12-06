# Plugin

> **Read this when** you change the preset or the application generator of `@mgremy/plugin`, or
> their templates.

## Generators

| Generator | Command                                           | Source                                          |
| --------- | ------------------------------------------------- | ----------------------------------------------- |
| `preset`  | `npx create-nx-workspace --preset=@mgremy/plugin` | `packages/angular/plugin/src/generators/preset` |
| `app`     | `nx g @mgremy/plugin:app`                         | `packages/angular/plugin/src/generators/app`    |

Each generator is a main file (`preset.ts`, `app.ts`) calling one function per concern in `lib/`
(`add-ci.ts`, `add-docker.ts`, `update-config.ts`...), with its templates in
`lib/_files/<concern>/`. Template files end with `__tmpl__` (and folders starting with a dot,
`.github__tmpl__`), so that the build and the tools of this repository ignore them.

## Preset

Creates a pnpm Nx workspace with `apps/` and `libs/`, the target defaults (lint, test with coverage,
build), ESLint, Prettier, commitlint, Husky and lint-staged, dependency-cruiser (`lint:deps`) and
the pnpm configuration. With `ci: github` (default), it adds the pull request workflow and the
opt-in Codecov upload, the same as this repository ([ci-and-release.md](ci-and-release.md)).

## Application

Wraps `@nx/angular:application`, then:

- adds Tailwind (PostCSS) and the `@mgremy/*` packages, at the version of the plugin (the packages
  are released together);
- replaces the global stylesheet (`@import 'tailwindcss'; @import '@mgremy/styles';`) and the root
  component;
- writes a `platform.ts` creating the configuration, the authentication (BFF) and the error handling
  (a toast) of the application with the factories of `@mgremy/core`, an `app.config.ts` providing
  them with the storage, the theme and the translations, a `main.ts` loading the configuration
  before the bootstrap, the environments, `assets/config.json` (`apiUrl`, `defaultLanguage`) and the
  translation files (no authorization: the application adds it when it needs it);
- serves the application under `/app/` (base href and nginx location), the path the BFF gateway
  routes to the front;
- adds the Docker image (non-root nginx on 8080, runtime config filled by `runtime-config.sh`) and
  its GitHub workflow when the workspace uses the GitHub CI;
- adds `@vitest/coverage-v8` at the version of the installed Vitest, and a `@<app-name>/*` path
  alias.

The templates are opinionated and made to work with the .NET backend template
[my-app_back](https://github.com/MGREMY/my-app_back) (BFF gateway, session, `/app/` path); the
generated application follows the frontend template `my-app_front`: change them together.

## Migrations

Breaking changes of the generated workspaces are shipped as Nx migrations, declared in
`packages/angular/plugin/migrations.json` (referenced by `nx-migrations` in the `package.json`, and
copied to the build output like `generators.json`). There is none yet.

To add one:

- add an entry to `generators` in `migrations.json`: `version` (the release version that ships it),
  `description` and `implementation` (`./src/migrations/<version>/<name>`);
- write `src/migrations/<version>/<name>.ts`, with a default export
  `(tree: Tree) => void | Promise<void>` and its `<name>.spec.ts` next to it, run on a virtual tree
  (`createTreeWithEmptyWorkspace` from `@nx/devkit/testing`);
- remove `src/migrations/.gitkeep` with the first one.

Users run them with `nx migrate @mgremy/plugin@<version>`, then `nx migrate --run-migrations`.

## Tests

`preset.spec.ts` and `app.spec.ts` run the generators on a virtual tree
(`createTreeWithEmptyWorkspace`) and check the files and the configuration they produce.

To try a generator or a migration for real, publish the packages to the local registry and create a
workspace from it: the `app` generator installs the `@mgremy/*` packages from the registry, see
[sandboxes](sandboxes.md#what-to-try-where) and
[ci-and-release.md](ci-and-release.md#trying-the-packages-locally).

## Pitfalls

- The dependency versions written by the app generator are in `app.ts`: bump them with the ones of
  this repository.
- `@nx/angular` exposes its generators through its `exports` map only: `add-angular-app.ts` imports
  `@nx/angular/generators` and references its typings directly.
