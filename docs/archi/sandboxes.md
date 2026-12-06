# Sandboxes

> **Read this when** you change `apps/sandbox-front` or `apps/sandbox-back`, or want to try a
> library, a generator or a migration in a real application.

The sandboxes are the applications the libraries are written against: a feature is written in its
package and used in the sandbox at the same time. They are committed, and never released, sent to
Codecov or shown in the documentation.

| Sandbox              | Origin                                                                                        | Uses the packages through                              |
| -------------------- | --------------------------------------------------------------------------------------------- | ------------------------------------------------------ |
| `apps/sandbox-front` | `@nx/angular:application`, then wired by hand                                                 | their sources (`tsconfig.base.json` paths)             |
| `apps/sandbox-back`  | Written by hand: there is no .NET template yet. The `mgremy-app` template will come out of it | `ProjectReference` ([.NET sandbox](dotnet.md#sandbox)) |

The front and the back are two separate processes, and the AppHost never launches the front:

```bash
pnpm exec nx serve sandbox-front                        # http://localhost:4300
dotnet run --project apps/sandbox-back/Sandbox.AppHost  # Aspire dashboard
```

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

- What an application owns (pagination models, wiring to its backend) goes in the sandbox, not in a
  package: the generators will produce it.
