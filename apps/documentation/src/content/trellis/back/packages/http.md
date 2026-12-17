---
name: HTTP
order: 2
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/MGremy.Platform.AspNetCore'
---

# HTTP

**MGremy.Platform.AspNetCore** serves the modules over HTTP: a module maps its routes, the package
adds the versions, the permissions, the validation and the errors.

## Composing an API

```csharp
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Modules.Extensions;

var builder = WebApplication.CreateBuilder(args);

// The application: its authentication, and the user it knows
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.AddModules(m => m
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs(), e => e.MapBlogs())
    .Module<PostsModuleDefinition>(posts => posts.AddPosts()));

var app = builder.Build();

app.UseModules();

app.Run();
```

`AddModules` is the one of [Modules](/trellis/back/packages/modules), with a second delegate for the
routes of the module. The routes of a disabled module do not exist.

`UseModules` adds, in this order:

1. the exception handler and the status code pages,
2. the authentication and the authorization,
3. `GET /modules`,
4. the routes of the active modules.

Add a middleware that must run before the authentication, such as the forwarded headers, before
`UseModules`. Forgetting `UseModules` stops the start.

`GET /modules` gives the ids of the active modules to any authenticated user. The front reads it to
activate its own modules ([@mgremy/core/modules](/trellis/front/packages/modules)).

## Routes

A module maps its routes on a `ModuleEndpointRouteBuilder`, which is an `IEndpointRouteBuilder`.

```csharp
using Asp.Versioning;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization.Extensions;
using MGremy.Platform.AspNetCore.Errors.Extensions;
using MGremy.Platform.AspNetCore.Modules;

public static class BlogsEndpoints
{
    extension(ModuleEndpointRouteBuilder e)
    {
        public void MapBlogs()
        {
            e.MapGet("/{id:guid}", GetBlogAsync)
                .HasApiVersion(1.0)
                .RequirePermission(BlogsPermissions.Read);

            e.MapPost("/", CreateBlogAsync)
                .HasApiVersion(1.0)
                .RequirePermission(BlogsPermissions.Write);

            // Only when the posts module is active
            if (e.IsActive("posts"))
                e.MapGet("/{id:guid}/posts", (Guid id) => TypedResults.Ok(id)).HasApiVersion(1.0);
        }
    }

    private static async Task<IResult> GetBlogAsync(Guid id, IGetBlog getBlog, CancellationToken ct)
    {
        return await getBlog.ExecuteAsync(id, ct) switch
        {
            BlogModel blog => TypedResults.Ok(blog),
            ServiceErrorResponse error => error.ToProblem(),
        };
    }

    private static async Task<IResult> CreateBlogAsync(
        CreateBlogApiRequest request,
        ICreateBlog createBlog,
        CancellationToken ct)
    {
        return await createBlog.ExecuteAsync(new CreateBlogQuery(request.Title), ct) switch
        {
            Guid id => TypedResults.Created($"/blogs/{id}", id),
            ServiceErrorResponse error => error.ToProblem(),
        };
    }
}
```

- The routes are under `/{id}`: `MapGet("/{id:guid}")` of `blogs` is `/blogs/{id}`.
- They require an authenticated user; `AllowAnonymous()` opens one.
- They have the id of the module as OpenAPI tag.
- `e.IsActive(id)` maps a route only when another module is active.

## The current user

The application tells who the user is, with a scoped `ICurrentUser`:

```csharp
using System.Security.Claims;
using MGremy.Platform.AspNetCore.Authorization;

internal sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;

    public CurrentUser(IHttpContextAccessor http)
    {
        _http = http;
    }

    public Task<Guid?> GetIdAsync(CancellationToken ct = default)
    {
        var value = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Task.FromResult<Guid?>(Guid.TryParse(value, out var id) ? id : null);
    }

    public Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct = default)
    {
        var permissions = _http.HttpContext?.User.FindAll("permission").Select(x => x.Value) ?? [];

        return Task.FromResult<IReadOnlySet<string>>(permissions.ToHashSet());
    }
}
```

| Method                | Returns                                                                               |
| --------------------- | ------------------------------------------------------------------------------------- |
| `GetIdAsync`          | The id of the user in the application, `null` when the caller is anonymous or unknown |
| `GetPermissionsAsync` | The permissions of the user; `*` grants all of them                                   |

It is required. Without it, the API does not start in `Development`, and answers 500 on its routes
in the other environments.

## Permissions

`RequirePermission` protects a route:

| Caller                                       | Answer         |
| -------------------------------------------- | -------------- |
| Anonymous                                    | 401            |
| Authenticated, but `GetIdAsync` gives `null` | 403            |
| Without the permission                       | 403            |
| With the permission, or with `*`             | The route runs |

The host refuses to start when a route requires a permission that no active module lists in its
`Permissions`.

## Validation

A request with a [FluentValidation](https://docs.fluentvalidation.net) validator is validated before
the route runs. The validator is found in the assembly of the route, even when it is `internal`:
there is nothing to register.

```csharp
using FluentValidation;

public sealed record CreateBlogApiRequest(string Title, List<string>? Tags);

internal sealed class CreateBlogApiRequestValidator : AbstractValidator<CreateBlogApiRequest>
{
    public CreateBlogApiRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Title).Must(x => x != "admin").WithErrorCode("blogs.title_reserved");
        RuleForEach(x => x.Tags).NotEmpty();
    }
}
```

An invalid request answers 400, with one error for each invalid value:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "code": "validation_failed",
  "errors": [
    { "pointer": "/title", "code": "max_length", "params": { "maxLength": 200 } },
    { "pointer": "/tags/1", "code": "required", "params": null }
  ],
  "traceId": "00-b112efa0fd99e1e5aa86d389b9263273-15eca6bf149d3fc6-02"
}
```

`pointer` is the JSON pointer of the value, empty for a rule on the whole request. The messages of
the rules and the submitted values are not sent.

| Rule                                                  | Code                    | Params                             |
| ----------------------------------------------------- | ----------------------- | ---------------------------------- |
| `NotEmpty`, `NotNull`                                 | `required`              |                                    |
| `IsInEnum`                                            | `invalid_value`         |                                    |
| `GreaterThan`                                         | `greater_than`          | `comparisonValue`                  |
| `GreaterThanOrEqualTo`                                | `greater_than_or_equal` | `comparisonValue`                  |
| `LessThan`                                            | `less_than`             | `comparisonValue`                  |
| `LessThanOrEqualTo`                                   | `less_than_or_equal`    | `comparisonValue`                  |
| `InclusiveBetween`                                    | `between`               | `from`, `to`                       |
| `ExclusiveBetween`                                    | `between_exclusive`     | `from`, `to`                       |
| `MinimumLength`                                       | `min_length`            | `minLength`                        |
| `MaximumLength`                                       | `max_length`            | `maxLength`                        |
| `Length`                                              | `length`                | `minLength`, `maxLength`           |
| `EmailAddress`                                        | `invalid_email`         |                                    |
| `Matches`                                             | `invalid_format`        |                                    |
| Any rule with `WithErrorCode("blogs.title_reserved")` | That code               | The other placeholders of the rule |
| Any other rule                                        | `invalid`               | The other placeholders of the rule |

- A validator registered in the services as `IValidator<T>` wins over the one of the assembly.
- Two validators of one request in the assembly stop the start: register the one to use.

## Errors

Every error is an `application/problem+json` with a `traceId`, whatever the `Accept` header: an
unknown route, a 401, a 403 or an exception. An exception answers 500 and says nothing of itself.

`ToProblem()` turns the error of a [use case](/trellis/back/packages/modules#use-cases) into a
problem, with its `code` and its `params`. The names of the params are in camelCase.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "code": "blogs.title_taken",
  "params": { "title": "My blog" },
  "traceId": "00-e27fc6ce8c8cbe8e4d27f8929168ce85-e43f5ec3759d6eff-02"
}
```

The codes common to every module are constants of `PlatformConstants.Errors`
(**MGremy.Platform.Abstractions**). To answer an exception of your own with a problem, register an
`IExceptionHandler` of ASP.NET Core: `UseModules` runs it.

## API versions

Each route declares its versions with `HasApiVersion`:

```csharp
e.MapGet("/count", () => 12).HasApiVersion(1.0);
e.MapGet("/count", () => new { Total = 12 }).HasApiVersion(2.0);
```

The caller chooses with the `X-Api-Version` header or the `api-version` query parameter, and gets
the version 1.0 without them. The answer lists the supported versions in `api-supported-versions`.

A version the route does not have answers 400. So does a route without `HasApiVersion`, for every
version: never forget it.

## OpenAPI

`AddModules` prepares one document for each version of the API. The host maps them, after
`UseModules`:

```csharp
app.MapOpenApi().WithDocumentPerVersion();
```

`/openapi/v1.json` holds the routes of the version 1.0 of every active module, `/openapi/v2.json`
the ones of the version 2.0.
