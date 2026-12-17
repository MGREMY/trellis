# ASP.NET Core

> **Read this when** you touch the HTTP side of the modules: `AddModules` / `UseModules` of an API,
> the routes, the permissions, the validation, the problems or the API versions.

`MGremy.Platform.AspNetCore` serves the modules over HTTP. It adds to `AddModules`
([platform](platform.md)) what every endpoint of a module shares, so that a module only maps its
routes.

## Composing an API

```csharp
var builder = WebApplication.CreateBuilder(args);

// The application: its authentication and the user it knows
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.AddModules(m => m
    .Core<UsersModuleDefinition>(users => users.AddUsers(), e => e.MapUsers())
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs(), e => e.MapBlogs(withPosts: e.IsActive(PostsModule.Id))));

var app = builder.Build();
app.UseModules();
app.Run();
```

`AddModules` of a `WebApplicationBuilder` calls the one of `MGremy.Platform`, then registers the
authentication and the authorization, the permission handler, the actor of the request, the API
versioning, the problem details, and checks the permissions at start. `Core` and `Module` take a
second delegate, the endpoints of the module: they are registered with its services, so a disabled
module has neither its routes nor its place in the OpenAPI documents.

`UseModules` adds the middlewares in the order they need (exception handler, status code pages,
authentication, authorization), maps `GET /modules`, then the endpoints of each active module.

## Routes

- The endpoints of a module are under `/{id}` and tagged with its id. There is one OpenAPI document
  per API version (`v1`), which holds every active module: the host maps them with
  `MapOpenApi().WithDocumentPerVersion()`.
- Every route requires an authenticated user by default; `AllowAnonymous()` opens one.
- `ModuleEndpointRouteBuilder.IsActive(id)` maps a route only when another module is active
  (`Optional` modules).
- `GET /modules` lists the ids of the active modules, for any authenticated user: the front reads it
  to activate its own modules ([modules](../common/modules.md#activation)).

## Permissions

The application registers its `ICurrentUser`: the id of the user in the application (`null` when
anonymous or unknown) and its permissions. Without it, every request answers 500.

```csharp
e.MapDelete("/{id:guid}", DeleteBlog).HasApiVersion(1.0).RequirePermission(BlogsPermissions.Delete);
```

| Caller                                    | Answer |
| ----------------------------------------- | ------ |
| anonymous                                 | 401    |
| authenticated, unknown to the application | 403    |
| without the permission                    | 403    |
| with the permission, or with `*`          | 200    |

The host refuses to start when an endpoint requires a permission no active module defines, or when
`UseModules` was not called.

`ICurrentActor` is the user of the request: a `UserActor` when `ICurrentUser` knows the caller, an
`AnonymousActor` otherwise. It is resolved once per request.

## Validation

A request is validated when it has a FluentValidation validator, found next to the endpoint (in its
assembly, internal ones included) or registered by the application, which wins. A request with
several validators in the assembly stops the start: register the one to use.

An invalid request answers 400 with the code `validation_failed` and one error per invalid value:
its JSON pointer, a stable code and the parameters of the rule, never the message nor the submitted
value.

```json
{
  "status": 400,
  "code": "validation_failed",
  "errors": [
    { "pointer": "/title", "code": "max_length", "params": { "maxLength": 200 } },
    { "pointer": "/tags/1", "code": "required" }
  ]
}
```

The built-in rules map to the codes of `PlatformConstants.Errors` (`required`, `max_length`,
`between`...). A custom code (`WithErrorCode`) is kept as is: prefix it with the module id
([errors](../common/modules.md#errors)). A rule without a code gets `invalid`.

## Problems

Every error is a problem (`application/problem+json`) with its `traceId`, whatever the `Accept`
header: 404 on an unknown route, 401 and 403 from the authorization, 500 without details on an
exception. An endpoint turns the error of a service into a problem with `ToProblem()`:

```csharp
return await service.ExecuteAsync(id, ct) switch
{
    ServiceErrorResponse error => error.ToProblem(),
    string title => TypedResults.Ok(new BlogTitleApiResponse(title)),
};
```

| Error            | Status |
| ---------------- | ------ |
| `NotFoundError`  | 404    |
| `ConflictError`  | 409    |
| `ForbiddenError` | 403    |
| `InvalidError`   | 400    |

The problem carries the `code` of the error and its `params`, in camelCase.

## API versions

Each endpoint declares its versions (`HasApiVersion(1.0)`). The caller chooses with the
`X-Api-Version` header or the `api-version` query parameter; without one, it gets the version 1.0.
The answer lists the supported versions, and an unsupported version answers a 400 problem.

## Pitfalls

- `Microsoft.AspNetCore.OpenApi` stays in 10: `Asp.Versioning.OpenApi` 10 requires
  `Microsoft.OpenApi` 2, and the version 11 requires `Microsoft.OpenApi` 3.
- No `ICurrentUser` registered: every request answers 500.
- `UseModules` not called: the host refuses to start.
- Every route of a module declares its versions (`HasApiVersion`): the module groups are versioned
  APIs.
- A permission must be declared by its module (`Permissions` of the definition) before an endpoint
  requires it.
