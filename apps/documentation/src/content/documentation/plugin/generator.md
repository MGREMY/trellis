---
name: Generators
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/plugin'
---

# Generators

**@mgremy/plugin** is an [Nx](https://nx.dev) plugin with three generators: a preset to create a
workspace, an Angular application using the **@mgremy/\*** libraries, and a module of that
application.

> The templates are very opinionated: tooling, CI, Docker image, authentication and configuration
> are already chosen. They are made to be used with the .NET backend template
> [my-app_back](https://github.com/MGREMY/my-app_back): its BFF gateway serves the application under
> `/app/`, holds the session (`/bff/user`, `/bff/login`) and proxies the API.

## Preset

Creates an Nx workspace with pnpm:

```bash
npx create-nx-workspace --preset=@mgremy/plugin
```

The workspace comes with:

- the `apps/` and `libs/` folders, and the lint, test and build defaults of every project;
- ESLint, Prettier, commitlint and Husky (pre-commit and commit-msg hooks);
- dependency-cruiser, run by the `lint:deps` script;
- the pnpm configuration (`pnpm-workspace.yaml`);
- a `README.md` with the commands and the rules of the layers.

### Options

| Option     | Values             | Default  | Description                       |
| ---------- | ------------------ | -------- | --------------------------------- |
| `pipeline` | `github` \| `none` | `github` | Adds the GitHub Actions workflows |

With `github`, the pull request workflow lints, tests and builds the affected projects. The coverage
is uploaded to [Codecov](https://codecov.io) once the `CODECOV_ENABLED` repository variable is set
to `true`.

## Angular application

```bash
nx g @mgremy/plugin:app
```

Based on the **@nx/angular:application** generator, it adds:

- **@mgremy/core**, **@mgremy/ng-primitives**, **@mgremy/ng-primitives-extended** and
  **@mgremy/styles**, with Tailwind (PostCSS) and the global stylesheet importing them;
- `libs/platform`, the link with the back: the [configuration](/documentation/core/config), the
  [authentication](/documentation/core/auth) and the
  [permissions](/documentation/core/authorization), the [error handling](/documentation/core/errors)
  (a toast), the pagination and the [translations](/documentation/core/translation);
- `libs/shell`, the layout around every page: navigation, breadcrumb, global search, top bar, the
  404 and forbidden pages;
- the native [modules](/documentation/core/modules) `users`, `roles` and `notifications`, which work
  with the back as they are: remove the ones you do not need;
- the runtime configuration (`assets/config.json`, with `apiUrl` and `defaultLanguage`): the
  environments only hold the values of development;
- a Docker image served by nginx, which fills the runtime configuration from the environment
  variables of the container, and its GitHub workflow when the workspace uses the `github` CI;
- the coverage provider of the tests (`test --coverage`).

The application is served under `/app/`, the path the BFF routes to the front.

### Options

| Option       | Type      | Default | Description                         |
| ------------ | --------- | ------- | ----------------------------------- |
| `name`       | `string`  |         | Name of the application             |
| `tags`       | `string`  | `app`   | Tags of the project (used for lint) |
| `prefix`     | `string`  | `app`   | Prefix of the components            |
| `skipFormat` | `boolean` | `false` | Skips the formatting of the files   |

## Module

```bash
nx g @mgremy/plugin:module blog-posts --app my-app
```

Creates an empty module under `libs/modules/<id>/`, split as every module of the application:

- `model`: what the other modules may import, with its permissions (`blog-posts:read` and
  `blog-posts:write`);
- `data-access`: the calls to its endpoints, empty;
- `feature`: its descriptor (`BLOG_POSTS_MODULE`), its routes and its translations, both empty.

What the module does is yours to write: see [modules](/documentation/core/modules), and the native
modules of the application as examples.

The module is declared in the `app.config.ts` of the application. The id is the one of the back
module: plural, in kebab-case.

### Options

| Option       | Type      | Default | Description                               |
| ------------ | --------- | ------- | ----------------------------------------- |
| `name`       | `string`  |         | Id of the module, the same as on the back |
| `app`        | `string`  |         | Application declaring the module          |
| `skipFormat` | `boolean` | `false` | Skips the formatting of the files         |
