---
name: Endpoints
order: 4
---

# Endpoints

An endpoint turns an HTTP request into a call to a service, and its result into a response. The
endpoints of a module are in its `Endpoints` project, under the id of the module: `/blogs`.

## Requests and validation

A request is a record, converted to the one of the service. Its validator is nested in it, written
with [FluentValidation](https://docs.fluentvalidation.net).

> MyWiki.Modules.Blogs.Endpoints/Requests/BlogCreateApiRequest.cs

```csharp
using FluentValidation;
using MyWiki.Modules.Blogs.Abstractions.Services;

namespace MyWiki.Modules.Blogs.Endpoints.Requests;

public sealed record BlogCreateApiRequest(string Title, string Content)
{
    public IBlogCreate.Request ToServiceRequest()
    {
        return new IBlogCreate.Request(Title, Content);
    }

    public sealed class Validator : AbstractValidator<BlogCreateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Content).NotNull();
        }
    }
}
```

> MyWiki.Modules.Blogs.Endpoints/Requests/BlogUpdateApiRequest.cs

```csharp
using FluentValidation;
using MyWiki.Modules.Blogs.Abstractions.Services;

namespace MyWiki.Modules.Blogs.Endpoints.Requests;

/// <param name="Version">The version read with the blog: the update is refused when the blog changed since.</param>
public sealed record BlogUpdateApiRequest(string Title, string Content, uint Version)
{
    public IBlogUpdate.Request ToServiceRequest(Guid id)
    {
        return new IBlogUpdate.Request(id, Title, Content, Version);
    }

    public sealed class Validator : AbstractValidator<BlogUpdateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Content).NotNull();
        }
    }
}
```

There is nothing to register: the validator is found and runs before the endpoint. An invalid
request answers 400 with codes, never texts:

```json
{
  "status": 400,
  "code": "validation_failed",
  "errors": [{ "pointer": "/title", "code": "max_length", "params": { "maxLength": 200 } }]
}
```

## Responses

> MyWiki.Modules.Blogs.Endpoints/Responses/BlogApiResponse.cs

```csharp
using MyWiki.Modules.Blogs.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Endpoints.Responses;

public sealed record BlogApiResponse(
    Guid Id,
    string Title,
    string Content,
    DateTimeOffset CreatedAt,
    uint Version)
{
    public BlogApiResponse(BlogServiceResponse value)
        : this(value.Id, value.Title, value.Content, value.CreatedAt, value.Version)
    {
    }
}
```

It looks like the response of the service, and is separate on purpose: the service can change
without breaking the front.

## Routes

The routes are in one class. The first half declares them:

> MyWiki.Modules.Blogs.Endpoints/Endpoints/BlogEndpoint.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization.Extensions;
using MGremy.Platform.AspNetCore.Errors.Extensions;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using MyWiki.Host.Api.Contracts.Requests;
using MyWiki.Host.Api.Contracts.Responses;
using MyWiki.Modules.Blogs.Abstractions.Responses;
using MyWiki.Modules.Blogs.Abstractions.Services;
using MyWiki.Modules.Blogs.Contracts;
using MyWiki.Modules.Blogs.Endpoints.Requests;
using MyWiki.Modules.Blogs.Endpoints.Responses;
using MyWiki.Services.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Endpoints.Endpoints;

internal static class BlogEndpoint
{
    extension(ModuleEndpointRouteBuilder builder)
    {
        public void MapBlogV1()
        {
            var api = builder.MapGroup(string.Empty)
                .HasApiVersion(1.0);

            api.MapMethods(string.Empty, ["QUERY"], V1.Get)
                .Produces<PaginationApiResponse<BlogApiResponse>>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .RequirePermission(BlogsPermissions.Read);

            api.MapGet("{id:guid}", V1.GetById)
                .Produces<BlogApiResponse>()
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequirePermission(BlogsPermissions.Read);

            api.MapPost(string.Empty, V1.Create)
                .Produces<BlogApiResponse>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(BlogsPermissions.Write);

            api.MapPut("{id:guid}", V1.Update)
                .Produces<BlogApiResponse>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(BlogsPermissions.Write);

            api.MapDelete("{id:guid}", V1.DeleteById)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequirePermission(BlogsPermissions.Write);
        }
    }

    private static class V1
    {
        // The methods below
    }
}
```

- `Produces` and `ProducesProblem` describe the answers in Scalar.
- `RequirePermission` protects the route, see [permissions](/trellis/back/module/permissions). A
  route without it still needs a signed-in user.

The second half is the methods, in the class `V1`:

```csharp
public static async Task<IResult> GetById(
    [FromRoute] Guid id,
    [FromServices] IBlogGetById service,
    CancellationToken ct = default)
{
    var result = await service.ExecuteAsync(id, ct);

    return result switch
    {
        ServiceErrorResponse error => error.ToProblem(),
        BlogServiceResponse response => TypedResults.Ok(new BlogApiResponse(response))
    };
}

public static async Task<IResult> Create(
    [FromBody] BlogCreateApiRequest req,
    [FromServices] IBlogCreate service,
    CancellationToken ct = default)
{
    var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

    return result switch
    {
        ServiceErrorResponse error => error.ToProblem(),
        BlogServiceResponse response => TypedResults.Created(
            $"/{BlogsModule.Id}/{response.Id}",
            new BlogApiResponse(response))
    };
}

public static async Task<IResult> Update(
    [FromRoute] Guid id,
    [FromBody] BlogUpdateApiRequest req,
    [FromServices] IBlogUpdate service,
    CancellationToken ct = default)
{
    var result = await service.ExecuteAsync(req.ToServiceRequest(id), ct);

    return result switch
    {
        ServiceErrorResponse error => error.ToProblem(),
        BlogServiceResponse response => TypedResults.Ok(new BlogApiResponse(response))
    };
}

public static async Task<IResult> DeleteById(
    [FromRoute] Guid id,
    [FromServices] IBlogDeleteById service,
    CancellationToken ct = default)
{
    var result = await service.ExecuteAsync(id, ct);

    return result switch
    {
        ServiceErrorResponse error => error.ToProblem(),
        ServiceSuccessResponse => TypedResults.NoContent()
    };
}
```

They all do the same: call the service, then handle its two results. `ToProblem()` answers the error
with its status, its code and its parameters:

```json
{ "status": 409, "code": "blogs.title_taken", "params": { "title": "My blog" } }
```

Last, map the class in the method that the template created:

> MyWiki.Modules.Blogs.Endpoints/Extensions/Extension.cs

```csharp
using MGremy.Platform.AspNetCore.Modules;
using MyWiki.Modules.Blogs.Endpoints.Endpoints;

namespace MyWiki.Modules.Blogs.Endpoints.Extensions;

public static class Extension
{
    extension(ModuleEndpointRouteBuilder blogs)
    {
        /// <summary>Map the endpoints of the module, under <c>/blogs</c>.</summary>
        public void MapBlogs()
        {
            blogs.MapBlogV1();
        }
    }
}
```

## A paginated list

The application has a source generator that writes the filters, the sorts and the pages of a list.
The contract uses the types shared by all the lists:

> MyWiki.Modules.Blogs.Abstractions/Services/IBlogGet.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MyWiki.Modules.Blogs.Abstractions.Responses;
using MyWiki.Services.Abstractions.Requests;
using MyWiki.Services.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Abstractions.Services;

public interface IBlogGet : IServiceAsync<PaginationServiceRequest, PaginationServiceResponse<BlogServiceResponse>>;
```

`[PaginationHandlerFor<Blog>]` on the service generates the method `ProcessPaginationRequest`:

> MyWiki.Modules.Blogs.Services/Services/BlogGet.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using MyWiki.Domain.Models;
using MyWiki.Domain.Models.Models;
using MyWiki.Modules.Blogs.Abstractions.Responses;
using MyWiki.Modules.Blogs.Abstractions.Services;
using MyWiki.Modules.Blogs.Services.ServiceProjections;
using MyWiki.Services;
using MyWiki.Services.Abstractions.Requests;
using MyWiki.Services.Abstractions.Responses;
using MyWiki.Services.Extensions;

namespace MyWiki.Modules.Blogs.Services.Services;

[PaginationHandlerFor<Blog>]
internal sealed class BlogGet : IBlogGet
{
    private readonly AppDbContext _db;

    public BlogGet(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<PaginationServiceResponse<BlogServiceResponse>>> ExecuteAsync(
        PaginationServiceRequest query,
        CancellationToken ct = default)
    {
        return await _db.Blogs
            .AsNoTracking()
            // The pages would overlap without an order. The sorts of the request replace it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .Select(BlogProjection.ToBlogServiceResponse)
            .ToPagedResponseAsync(query.PageNumber, query.PageSize, countAsync, ct);
    }
}
```

The endpoint, in the class `V1`:

```csharp
public static async Task<IResult> Get(
    [FromBody] PaginationApiRequest req,
    [FromServices] IBlogGet service,
    CancellationToken ct = default)
{
    var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

    return result switch
    {
        ServiceErrorResponse error => error.ToProblem(),
        PaginationServiceResponse<BlogServiceResponse> response => TypedResults.Ok(
            new PaginationApiResponse<BlogApiResponse>(response)
            {
                Data = response.Data.Select(x => new BlogApiResponse(x))
            })
    };
}
```

Its route uses the method `QUERY`: a read, like `GET`, with a body. Every part of the body is
optional:

```json
{
  "pageNumber": 1,
  "pageSize": 15,
  "sortRequests": [
    { "propertyName": "title", "isDescending": false },
    { "propertyName": "id", "isDescending": false }
  ],
  "filterRequests": [
    { "propertyName": "title", "filterOperator": 6, "value": "wiki", "filterLogic": 0 }
  ]
}
```

| `filterOperator` | Means                  | For            |
| ---------------- | ---------------------- | -------------- |
| `0`, `1`         | equal, not equal       | every type     |
| `2`, `3`         | less than, or equal    | numbers, dates |
| `4`, `5`         | greater than, or equal | numbers, dates |
| `6`, `7`         | contains, or not       | texts          |
| `8`, `9`         | starts with, ends with | texts          |

`filterLogic` combines a filter with the ones before it: `0` for and, `1` for or.

- End the sorts with a unique property such as `id`: without it, rows with equal values can move
  from one page to another.
- **Every public property of the entity can be filtered**, and those of the entities it links to,
  even when the response does not show them. Do not paginate an entity that holds a secret.
- An unknown property answers 400 with the code `invalid_pagination_request`.

## The search

The global search of the front asks each module for what matches a text. Give the module a route
`search`, which answers in the shape shared by all the modules: an id, a title and an optional
description.

> Src/Domain/MyWiki.Domain.Specifications/BlogSpecifications/BlogMatchesTextSpec.cs

```csharp
using System.Linq.Expressions;
using MGremy.Specifications;
using MyWiki.Domain.Models.Models;

namespace MyWiki.Domain.Specifications.BlogSpecifications;

/// <summary>The title contains the text, whatever the case.</summary>
public sealed class BlogMatchesTextSpec : ISpecification<Blog>
{
    private readonly string _text;

    public Expression<Func<Blog, bool>> Criteria => x => x.Title.ToLower().Contains(_text);

    public BlogMatchesTextSpec(string text)
    {
        _text = text.ToLowerInvariant();
    }
}
```

> MyWiki.Modules.Blogs.Abstractions/Services/IBlogSearch.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MyWiki.Services.Abstractions.Requests;
using MyWiki.Services.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Abstractions.Services;

public interface IBlogSearch : IServiceAsync<SearchServiceRequest, SearchItemServiceResponse[]>;
```

Add the projection to `BlogProjection`, with `using MyWiki.Services.Abstractions.Responses;`:

> MyWiki.Modules.Blogs.Services/ServiceProjections/BlogProjection.cs

```csharp
internal static readonly Expression<Func<Blog, SearchItemServiceResponse>> ToSearchItemServiceResponse = blog =>
    new SearchItemServiceResponse
    {
        Id = blog.Id,
        Title = blog.Title
    };
```

> MyWiki.Modules.Blogs.Services/Services/BlogSearch.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyWiki.Domain.Models;
using MyWiki.Domain.Specifications.BlogSpecifications;
using MyWiki.Modules.Blogs.Abstractions.Services;
using MyWiki.Modules.Blogs.Services.ServiceProjections;
using MyWiki.Services.Abstractions.Requests;
using MyWiki.Services.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Services.Services;

internal sealed class BlogSearch : IBlogSearch
{
    private readonly AppDbContext _db;

    public BlogSearch(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<SearchItemServiceResponse[]>> ExecuteAsync(
        SearchServiceRequest query,
        CancellationToken ct = default)
    {
        return await _db.Blogs
            .AsNoTracking()
            .Spec(new BlogMatchesTextSpec(query.Query))
            .OrderBy(x => x.Title)
            .Take(query.Take)
            .Select(BlogProjection.ToSearchItemServiceResponse)
            .ToArrayAsync(ct);
    }
}
```

Then the route, in `MapBlogV1`, and its method, in the class `V1`:

> MyWiki.Modules.Blogs.Endpoints/Endpoints/BlogEndpoint.cs

```csharp
api.MapGet("search", V1.Search)
    .Produces<IEnumerable<SearchItemApiResponse>>()
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .RequirePermission(BlogsPermissions.Read);
```

```csharp
public static async Task<IResult> Search(
    [AsParameters] SearchApiRequest req,
    [FromServices] IBlogSearch service,
    CancellationToken ct = default)
{
    var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

    return result switch
    {
        ServiceErrorResponse error => error.ToProblem(),
        SearchItemServiceResponse[] response => TypedResults.Ok(
            response.Select(x => new SearchItemApiResponse(x)))
    };
}
```

`GET /api/blogs/search?q=wiki&take=5` gives the first five. `q` is required, and `take` goes from 1
to 50, 5 by default: `SearchApiRequest` checks them. The front
[uses this route](/trellis/front/module/navigation) in its search bar.

## Versions

Each group of routes declares its version with `HasApiVersion`. The caller chooses with the
`X-Api-Version` header, or `?api-version=2.0` in the address. Without one, it gets the version 1.0.

When an answer must change without breaking its callers, add a version next to the first one. Here
the version 2 only gives the title:

```csharp
public sealed record BlogSummaryApiResponse(Guid Id, string Title)
{
    public BlogSummaryApiResponse(BlogServiceResponse value)
        : this(value.Id, value.Title)
    {
    }
}
```

```csharp
public void MapBlogV2()
{
    var api = builder.MapGroup(string.Empty)
        .HasApiVersion(2.0);

    api.MapGet("{id:guid}", V2.GetById)
        .Produces<BlogSummaryApiResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .RequirePermission(BlogsPermissions.Read);
}
```

Its method goes in a class `V2`, next to `V1`:

```csharp
private static class V2
{
    public static async Task<IResult> GetById(
        [FromRoute] Guid id,
        [FromServices] IBlogGetById service,
        CancellationToken ct = default)
    {
        var result = await service.ExecuteAsync(id, ct);

        return result switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            BlogServiceResponse response => TypedResults.Ok(new BlogSummaryApiResponse(response))
        };
    }
}
```

Then call `blogs.MapBlogV2()` after `blogs.MapBlogV1()`. Each version has its own document in
Scalar.

The rest of what the API does with a route is in [HTTP](/trellis/back/packages/http).
