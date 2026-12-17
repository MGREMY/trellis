# Plugin

> **Read this when** you change the preset or the application generator of `@mgremy/plugin`, their
> templates, or write a migration.

## Generators

| Generator | Command                                           | Source                                          |
| --------- | ------------------------------------------------- | ----------------------------------------------- |
| `preset`  | `npx create-nx-workspace --preset=@mgremy/plugin` | `packages/angular/plugin/src/generators/preset` |
| `app`     | `nx g @mgremy/plugin:app`                         | `packages/angular/plugin/src/generators/app`    |
| `module`  | `nx g @mgremy/plugin:module <id> --app <app>`     | `packages/angular/plugin/src/generators/module` |

Each generator is a main file (`preset.ts`, `app.ts`) calling one function per concern in `lib/`
(`add-ci.ts`, `add-docker.ts`, `update-config.ts`...), with its templates in
`lib/_files/<concern>/`. Template files end with `__tmpl__` (and folders starting with a dot,
`.github__tmpl__`), so that the build and the tools of this repository ignore them.

## Preset

Creates a pnpm Nx workspace with `apps/` and `libs/`, the target defaults (lint, test with coverage,
build), ESLint, Prettier, commitlint, Husky and lint-staged, dependency-cruiser (`lint:deps`) and
the pnpm configuration. With `pipeline: github` (default), it adds the pull request workflow and the
opt-in Codecov upload, the same as this repository
([ci-and-release.md](../common/ci-and-release.md)).

The option is not named `ci`: `create-nx-workspace` uses that name as an alias of `nxCloud`, and
passes its value to the preset.

## Application

Wraps `@nx/angular:application` (standalone, zoneless, esbuild, Vitest, no e2e), then:

- adds Tailwind (PostCSS), the `@mgremy/*` packages at the version of the plugin (the packages are
  released together) and `@microsoft/signalr` (the notifications);
- replaces the global stylesheet (`@import 'tailwindcss'; @import '@mgremy/styles';`), the root
  component, `main.ts` (loads the configuration before the bootstrap), `app.config.ts` (the
  composition root: the platform, the shell, the modules) and `app.routes.ts` (the shell around
  every page, the routes of the modules), with `assets/config.json` and the translation files of the
  application;
- generates the libraries under `libs/` (`add-library.ts`, see below);
- serves the application under `/app/` (base href and nginx location), the path the BFF gateway
  routes to the front;
- adds the Docker image (non-root nginx on 8080, runtime config filled by `runtime-config.sh`) and
  its GitHub workflow when the workspace uses the GitHub CI;
- adds `@vitest/coverage-v8` at the version of the installed Vitest, and a `@<app-name>/*` path
  alias.

The templates follow the same rules as a hand-written application: a file loaded by an `import()`
(page, routes, providers, search, slot component) has a default export, so that it is loaded with
`() => import('./users.routes')` and no `.then`; a component with a template file lives in its own
folder (`pages/user-list/user-list.page.{ts,html}`), a small template stays in `template:`.

### Libraries

`add-library.ts` wraps `@nx/angular:library`, replaces its example component and its README with the
templates of `lib/_files/<templates>/` (plus `lib/_files/library/`, the ESLint config), and sets the
tag and the import path. A library that already exists, generated with another application of the
workspace, is left untouched.

| Library                         | Import path              | Tag            | Content                                                                                                               |
| ------------------------------- | ------------------------ | -------------- | --------------------------------------------------------------------------------------------------------------------- |
| `libs/platform`                 | `@libs/platform`         | `platform`     | configuration and environments, authentication and permissions, errors, pagination, toasts, translations, shell slots |
| `libs/shell`                    | `@libs/shell`            | `shell`        | layout, navigation, breadcrumb, global search, forbidden and not found pages                                          |
| `libs/modules/<id>/model`       | `@libs/<id>/model`       | `module-model` | schemas, error codes, permissions, slots: what the other modules may import                                           |
| `libs/modules/<id>/data-access` | `@libs/<id>/data-access` | `module`       | the endpoints of the module                                                                                           |
| `libs/modules/<id>/feature`     | `@libs/<id>/feature`     | `module`       | the descriptor (`<ID>_MODULE`), pages, search, error handler, translations                                            |

The native modules are generated with every application (`add-modules.ts`), and the user removes the
ones they do not need:

- `users`: the users (list, detail, deletion); the back fills them from the token, nothing is
  edited. The page of a user has a tab slot (`USER_DETAIL_TABS`);
- `roles` (requires `users`): the roles, their permissions and inclusions, and a tab on the page of
  a user to give them;
- `notifications`: no page, a bell added to the top bar of the shell through the `SHELL_TOOLBAR`
  slot of the platform, with the SignalR stream of the back.

Their routes are the ones of the back (`/api/users`, `/api/roles`, `/api/notifications`), the
paginated lists use `QUERY`. The preset enforces the layers: the module boundaries
(`eslint.config.mjs`: `app` → `platform`, `shell`, `module`; `shell` → `platform`; `module` →
`platform`, `module`, `module-model`) and dependency-cruiser (between modules, only their `model`;
no `data-access` → `feature`; only `libs/platform/src/lib/config.ts` reads the environments). The
generated workspace has no markdown documentation: the rules for the AI agents are published with
the documentation site (`llms.txt`).

The templates are opinionated and made to work with the .NET backend template
[my-app_back](https://github.com/MGREMY/my-app_back) (BFF gateway, session, `/app/` path); the
generated application follows the frontend template `my-app_front`: change them together.

## Module

Generates the three libraries of a module with the `addLibrary` of the application generator, from
its own templates (`lib/_files/{model,data-access,feature}`), then declares it in the
`app.config.ts` of the application (`register-module.ts`: the import, and the descriptor at the end
of the list of `provideAppModules`; a list written another way is left with a warning).

- The id is checked as on the back (lowercase words separated by dashes) and must not exist yet.
- The module is empty on purpose, as on the back ([templates](../back/templates.md)): its `read` and
  `write` permissions in `model`, an index exporting nothing in `data-access`, and in `feature` its
  descriptor, an empty list of routes and empty translation files. No entity, API call or page: only
  the user knows what the module does.
- The templates read the names of the id (`idClass`, `idConstant`) and the prefix of the
  application. Their structure is the one of the native modules: change them together.

## Migrations

Breaking changes of the generated workspaces are shipped as Nx migrations, declared in
`packages/angular/plugin/migrations.json` (referenced by `nx-migrations` in the `package.json`, and
copied to the build output like `generators.json`): `generators` for the code, `packageJsonUpdates`
for the versions of the `@mgremy/*` packages (`alwaysAddToPackageJson: false`; the plugin itself is
handled by `nx migrate`). The user page is
[migrations.md](../../../apps/documentation/src/content/documentation/plugin/migrations.md): update
it with each migration. There is none yet: 0.26 is the first version of the generated workspaces.

To add a migration:

- add an entry to `generators` in `migrations.json`: `version` (the release version that ships it),
  `description` and `implementation` (`./src/migrations/<version>/<name>`), and the
  `packageJsonUpdates` of that version;
- write `src/migrations/<version>/<name>.ts`, with a default export
  `(tree: Tree) => void | Promise<void>`, and its specs next to it, run on a virtual tree
  (`createTreeWithEmptyWorkspace` from `@nx/devkit/testing`). Test helpers live in `*.testing.ts`
  files, which the build leaves out. A migration validates before it changes anything, warns about
  what it cannot rewrite safely, and changes nothing on a second run;
- document it on the user page.

Users run them with `nx migrate @mgremy/plugin@<version>`, then `nx migrate --run-migrations`.

## Tests

`preset.spec.ts` and `app.spec.ts` run the generators on a virtual tree
(`createTreeWithEmptyWorkspace`) and check the files and the configuration they produce. The specs
of a migration do the same with a workspace of the previous version, whose generated files are
fixtures.

To try a generator or a migration for real, publish the packages to the local registry and create a
workspace from it: the `app` generator installs the `@mgremy/*` packages from the registry.

### Running the generators locally

1. Start the local registry (Verdaccio, http://localhost:4873), in a terminal of its own that stays
   open. It serves what is published to it, and the other packages from npm:

   ```bash
   pnpm exec nx run @mgremy/trellis:local-registry
   ```

2. Build the npm packages, and give them a version that is not on npm. Every published version is
   refused a second time: take the next one (`99.0.0-local.2`) after each change. The major `99`
   keeps npm out: the application asks for `^<version>`, and a `0.0.0-…` range also matches the
   prereleases of npm, such as the `0.0.0-stage` placeholder that cannot be installed.

   ```bash
   pnpm exec nx run-many -t build -p 'packages/angular/*'
   pnpm exec nx release version 99.0.0-local.1 --dry-run=false --git-commit=false --git-tag=false
   ```

3. Publish them to the local registry, only the npm ones: the .NET packages would go to nuget.org.

   ```bash
   pnpm exec nx run-many -t nx-release-publish -p 'packages/angular/*' --registry=http://localhost:4873
   ```

4. Revert the version bump in this repository (the `package.json` and `.csproj` files that
   `git diff` shows): it is only for the registry.

5. Outside of this repository, in a terminal pointed at the registry, create a workspace with the
   preset, then run the generators in it. The variables send every install to the registry, those of
   the generators included (pnpm 11 only reads its own):

   ```bash
   export npm_config_registry=http://localhost:4873 pnpm_config_registry=http://localhost:4873
   npx create-nx-workspace@latest trellis-try --preset=@mgremy/plugin@99.0.0-local.1 --packageManager=pnpm
   cd trellis-try
   pnpm exec nx g @mgremy/plugin:app my-app
   pnpm exec nx g @mgremy/plugin:module blog-posts --app my-app
   ```

To try a fix, publish the next version (steps 2 to 4), then update the plugin of the workspace
(`pnpm add -D @mgremy/plugin@99.0.0-local.2`) or create a new one. `tmp/local-registry` holds what
was published: delete it to start over with `99.0.0-local.1`.

The registry only serves npm packages: for the NuGet ones, see
[ci-and-release.md](../common/ci-and-release.md#trying-the-packages-locally).

## Pitfalls

- The dependency versions written by the app generator are in `app.ts`: bump them with the ones of
  this repository.
- `@nx/angular` exposes its generators through its `exports` map only: import
  `@nx/angular/generators`, never a deep path.
- The HTML templates are not formatted by Prettier (`prettier.config.mjs`): their element names
  carry `<%= prefix %>`. Format them by hand: one attribute per line, the `>` of the opening tag at
  the end of its last attribute, the text on its own line, the closing tag on its own line.
- A module template imports the others through `@libs/<id>/<part>`, never `@libs/modules/...`: the
  `modules/` folder is not in the import path.
