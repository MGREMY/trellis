# Templates

> **Read this when** you change the `dotnet new` templates, or want to try them before a release.

`MGremy.Templates` (`packages/dotnet/templates`) is the .NET side of the
[plugin](../front/plugin.md): `dotnet new mgremy-app` generates an application. The template is a
real solution named `MyApp`, in `app/`: `-n` replaces `MyApp` and `myApp` in the files and in their
names.

`dotnet new mgremy-module -n Blogs --app MyWiki` adds a business module to this application, from
`module/`:

- The module is empty on purpose: four projects, its id, its `read` and `write` permissions, its
  definition, and the `AddBlogs` and `MapBlogs` methods. No entity, service or route: only the user
  knows what the module does. Its structure is the one of `users`: change them together.
- `--app` is required: the engine cannot find the name of the application.
- The engine adds the project references to the hosts. It does not edit code: the rest is printed as
  lines to paste (`manualInstructions` of `template.json`).
- The projects are not added to the solution by the engine: its action fails on the projects already
  in the `.slnx`. The printed command uses `--include-references false`.

## Running the template locally

A generated application asks for the `MGremy.*` packages in the version of its template: all of them
are packed together, in a folder used as a NuGet source. No version is changed in the repository.

1. Pack everything in a version that is not on nuget.org. NuGet keeps every version it has seen:
   take the next one (`99.0.0-local.2`) after each change, even when only the template changed.

   ```bash
   dotnet pack MGremy.slnx -p:Version=99.0.0-local.1 -p:PackageOutputPath="$PWD/tmp/local-nuget"
   dotnet restore MGremy.slnx
   ```

   The restore puts back the version of the repository, which the next `pack` by Nx would otherwise
   not use for the dependencies.

2. Install the template:

   ```bash
   dotnet new install "$PWD/tmp/local-nuget/MGremy.Templates.99.0.0-local.1.nupkg"
   ```

3. Outside of this repository, create a folder whose `nuget.config` knows the local source, and
   generate the application in it. Replace `<trellis>` with the path of this repository:

   ```bash
   mkdir trellis-back-try && cd trellis-back-try
   dotnet new nugetconfig
   dotnet nuget add source <trellis>/tmp/local-nuget --name local --configfile nuget.config
   dotnet new mgremy-app -n MyWiki
   ```

4. Build it and start it. Docker must be running, with the ports 5230, 5299, 5433, 5672, 6379 and
   8080 free:

   ```bash
   cd MyWiki
   dotnet build MyWiki.slnx
   dotnet run --project Src/AppHost
   ```

   The console gives the address of the Aspire dashboard. The Migrator finishes before the API
   starts, then the Gateway starts. The Worker handles the messages.

   | What             | Address                          | Account                                   |
   | ---------------- | -------------------------------- | ----------------------------------------- |
   | Aspire dashboard | http://localhost:15252           | the link with its token is in the console |
   | Gateway          | http://localhost:5299            | none                                      |
   | Application      | http://localhost:5299/app        | `user` or `admin`, password `password`    |
   | Scalar           | http://localhost:5299/api/scalar | `user` or `admin`, password `password`    |
   | API              | http://localhost:5230            | a Bearer token, without the Gateway       |
   | Front            | http://localhost:4200            | started on its own, opened through `/app` |
   | Keycloak         | http://localhost:8080            | `admin`, password `password`              |
   | PostgreSQL       | `localhost:5433`                 | `postgres`, password `password`           |
   | Redis            | `localhost:6379`                 | password `password`                       |
   | RabbitMQ         | `localhost:5672`                 | `guest`, password `password`              |

   The Worker and the Migrator listen to nothing: their logs are in the dashboard.

   The browser only talks to the Gateway (port 5299). `/app` is the front, which the AppHost does
   not start: run it on its own, on http://localhost:4200. Without it, sign in with
   http://localhost:5299/bff/login?returnUrl=/bff/user: the Gateway creates the user in the API,
   then shows the session.

   In Scalar, `GET /users/me` and `GET /notifications` work once the user signed in through the
   Gateway: they need no permission. The list is empty, no native module sends any. The Worker gives
   the `superadmin` role to the first user, a few seconds after their first sign-in: the other
   routes answer 403 before that, and to the next users until they have a role.

5. Add a module, from `MyWiki`, then do what the command prints:

   ```bash
   dotnet new mgremy-module -n Blogs --app MyWiki
   ```

To build the Docker images of this application, its local packages must be in its folder: Docker
does not see the rest of the disk, and the `.dockerignore` leaves the `.nupkg` files out. In
`MyWiki`:

```bash
cp -r <trellis>/tmp/local-nuget local-nuget
cp ../nuget.config .
dotnet nuget update source local --source ./local-nuget --configfile nuget.config
sed -i '/\.nupkg$/d' .dockerignore
```

Then run the `docker build` commands of its README. An application generated from a published
version needs none of this.

To try a change, do the steps 1 and 2 again with the next version, then generate a new application.

To clean up:

```bash
dotnet new uninstall MGremy.Templates
rm -r tmp/local-nuget
docker volume ls --filter name=apphost-
```

The last command lists the data of PostgreSQL and Keycloak, kept between two runs: delete the ones
of the application with `docker volume rm`. Keycloak only imports its realm into an empty volume.

## Database types

The entities of `app/` never use a type of one database (`jsonb`): the user may change the provider.
JSON is stored as a text, with a value converter: `ToJson()` of EF Core only maps a known C# type,
not a free `JsonElement`. The ids come from `GuidVersion7ValueGenerator` (`Guid.CreateVersion7()`).

The one exception is the version of the entities (`IVersioned`, the `xmin` of PostgreSQL): databases
have no common mechanism, so the README of the application says what to change.
