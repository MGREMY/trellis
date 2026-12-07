# Sandboxes

> **Read this when** you change `apps/sandbox-front` or `apps/sandbox-back`, or want to try a
> library, a generator or a migration in a real application.

The sandboxes are the applications the libraries are written against: a feature is written in its
package and used in the sandbox at the same time. They are committed, and never released, sent to
Codecov or shown in the documentation.

| Sandbox              | Origin                                                                                        | Uses the packages through                              |
| -------------------- | --------------------------------------------------------------------------------------------- | ------------------------------------------------------ |
| `apps/sandbox-front` | Written by hand: the `app` and `module` generators of the plugin will come out of it          | their sources (`tsconfig.base.json` paths)             |
| `apps/sandbox-back`  | Written by hand: there is no .NET template yet. The `mgremy-app` template will come out of it | `ProjectReference` ([.NET sandbox](dotnet.md#sandbox)) |

The front and the back are two separate processes, and the AppHost never launches the front:

```bash
pnpm exec nx serve sandbox-front                        # http://localhost:4300/app/
dotnet run --project apps/sandbox-back/Sandbox.AppHost  # Aspire dashboard
```

## The front sandbox

A modular application using all of `@mgremy/core`, and the reference of what the generators produce.

```
apps/sandbox-front/
├── src/app/                 Composition root: bootstrap, providers (one line per module), routes, home page
├── src/fake-back/           Simulated backend, development only
├── public/                  Runtime configuration (assets/config.json), translations of the application
└── libs/                    One Nx project per library
    ├── platform/            Wiring to the backend: config, auth, errors, pagination format, toasts, translations
    ├── shell/               Layout, navigation, breadcrumb, notifications, search, 404 and forbidden pages
    └── modules/<id>/
        ├── model/           Schemas, error codes, slots: the only library another module can import
        ├── data-access/     HttpClient calls, each one receiving the error handler
        └── feature/         Descriptor (module.ts), routes, pages, translations, search, notifications
```

- Aliases: `@sandbox/platform`, `@sandbox/shell`, `@sandbox/<id>/<library>` (`tsconfig.base.json`).
- Layers: the `sandbox-*` tags (`eslint.config.mjs`), and dependency-cruiser for the imports between
  modules.
- `module.ts` is in the main bundle: it only has `import()`, besides the slots of a `model`.
- `posts` requires `blogs` and adds a tab to its page (`BLOG_DETAIL_TABS`). `blogs` uses `posts`
  when it is active (`optional`): a link and the route `/blogs/:blogId/posts`.
- What several modules display (pager, sortable header, toast) is in `platform`: a module cannot
  import the shell. Its texts are in the translations of the shell.

### Simulated backend

`nx serve sandbox-front` needs no backend: `/bff/**` and `/api/**` are answered in memory
(`fakeBack: true` in `environment.development.ts`). The query of the first page chooses the state,
everything being active by default:

| URL                                 | State                                    |
| ----------------------------------- | ---------------------------------------- |
| `/app/?modules=`                    | No module                                |
| `/app/?modules=blogs`               | `blogs` without its optional module      |
| `/app/?modules=posts`               | Nothing active: `posts` requires `blogs` |
| `/app/blogs?permissions=`           | Forbidden page                           |
| `/app/blogs?permissions=blogs:read` | Read only: no form, no `posts`           |

The first write is refused with `csrf_token_invalid` to exercise the retry, and a notification is
pushed every 30 seconds. The data are lost when the page is reloaded, and so is the query once the
router has changed page.

To use the real backend, serve the front behind the Gateway, which routes `/app/` to it:

```bash
pnpm exec nx serve sandbox-front --configuration=gateway
```

The simulated backend is behind `ngDevMode`: a production build does not contain it.

## What to try where

| To try                                   | Use                                                                                                          |
| ---------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| A library change (Angular or .NET)       | The sandbox: it sees the sources, nothing to publish                                                         |
| A generator or a migration of the plugin | A workspace created outside this repository, with the packages published to the local registry (Verdaccio)   |
| A NuGet package as a user gets it        | A project outside this repository, with `dist/packages/dotnet` as a NuGet source after `nx run-many -t pack` |

The `app` generator installs the `@mgremy/*` packages from the npm registry, at the version of the
plugin. That is what users get, and why the local registry exists: it serves the versions that are
not on npm yet, so generators and migrations can be tried as they are written
([trying the packages locally](ci-and-release.md#trying-the-packages-locally)).

## Pitfalls

- What an application owns (such as the wiring to its backend) goes in the sandbox, not in a
  package: the generators will produce it.
- A library of `libs/` is not covered by the targets of `sandbox-front`: run them all with
  `pnpm exec nx run-many -t lint typecheck test -p 'sandbox-*'`.
- A module class created outside its routes (search provider, slot component) does not have their
  providers: the component provides its API itself, the search provider creates it.
