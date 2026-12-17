---
name: Create a module
order: 1
---

# Create a module

A module is a feature of the application: its data, its rules and its routes. The template creates
an empty one; the next pages fill it, with the same example: a module `Blogs` in an application
`MyWiki`.

## Generate it

From the root of the application:

```bash
dotnet new mgremy-module -n Blogs --app MyWiki
```

| Option         | Required | Does                                              |
| -------------- | -------- | ------------------------------------------------- |
| `-n`, `--name` | yes      | Name of the module, plural and in PascalCase      |
| `--app`        | yes      | Name of the application, as given to `mgremy-app` |

The id of the module is its name in kebab-case: `Blogs` gives `blogs`, `BlogPosts` gives
`blog-posts`. Everything the module owns starts with this id: its routes, its permissions, its error
codes.

## What you get

```text
Src/Modules/Blogs/
├── MyWiki.Modules.Blogs.Contracts/
│   ├── BlogsModule.cs                The id
│   └── BlogsPermissions.cs           blogs:read and blogs:write
├── MyWiki.Modules.Blogs.Abstractions/
│   └── BlogsModuleDefinition.cs      The definition: id, permissions, modules it needs
├── MyWiki.Modules.Blogs.Services/
│   └── Extensions/Extension.cs       AddBlogs(), empty
└── MyWiki.Modules.Blogs.Endpoints/
    └── Extensions/Extension.cs       MapBlogs(), empty
```

The module has no entity, no service and no route: they are yours to write. The role of each project
is in the [structure](/trellis/back/application/structure).

The command also references the `Endpoints` project from the API, and the `Services` one from the
API and the Worker. It does not edit your code: it prints the four steps below.

## 1. Add the projects to the solution

```bash
dotnet sln add --include-references false -s Src/Modules/Blogs Src/Modules/Blogs/MyWiki.Modules.Blogs.Contracts Src/Modules/Blogs/MyWiki.Modules.Blogs.Abstractions Src/Modules/Blogs/MyWiki.Modules.Blogs.Services Src/Modules/Blogs/MyWiki.Modules.Blogs.Endpoints
```

## 2. Declare it in the API

> Src/Host/MyWiki.Host.Api/Program.cs

```csharp
using MyWiki.Modules.Blogs.Abstractions;
using MyWiki.Modules.Blogs.Endpoints.Extensions;
using MyWiki.Modules.Blogs.Services.Extensions;
```

```csharp
builder.AddModules(modules => modules
    .Module<BlogsModuleDefinition>(
        blogs => blogs.AddBlogs(),
        endpoints => endpoints.MapBlogs())
    // ... the other modules
```

## 3. Declare it in the Worker

The Worker runs the same modules as the API, without their endpoints.

> Src/Host/MyWiki.Host.Worker/Program.cs

```csharp
using MyWiki.Modules.Blogs.Abstractions;
using MyWiki.Modules.Blogs.Services.Extensions;
```

```csharp
builder.AddModules(modules => modules
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs())
    // ... the other modules
```

## 4. Activate it

A module is not active until the configuration says so. On your machine, add it to the `Modules`
section of both `appsettings.Development.json`.

> Src/Host/MyWiki.Host.Api/appsettings.Development.json

```json
"Modules": {
  "Blogs": { "Enabled": true }
}
```

> Src/Host/MyWiki.Host.Worker/appsettings.Development.json

```json
"Modules": {
  "Blogs": { "Enabled": true },
  "Notifications": {
    "Retention": "90.00:00:00"
  }
}
```

This file is only read in development. Everywhere else, activate the module with an environment
variable, on the API and on the Worker, as in [Docker](/trellis/back/application/docker):

```bash
Modules__Blogs__Enabled=true
```

With only one of them, the module runs by halves: routes without message handlers, or the opposite.

## Check it

```bash
dotnet build MyWiki.slnx
```

Once the application runs, `GET /api/modules` lists `blogs`.

## Next

1. [Entity and migration](/trellis/back/module/data)
2. [Services and errors](/trellis/back/module/services)
3. [Endpoints](/trellis/back/module/endpoints)
4. [Permissions](/trellis/back/module/permissions)
5. [Messages and notifications](/trellis/back/module/messages)

The front has its own generator, which creates the module with the same id: see the
[front-end module](/trellis/front/module/create).
