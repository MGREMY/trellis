---
name: Services and errors
order: 3
---

# Services and errors

A service is one use case: create a blog, read one, delete one. Its interface is in `Abstractions`,
its class in `Services`, and it returns a value or an error.

## The contract

A service implements `IServiceAsync<TQuery, TResult>`, or `IServiceAsync<TQuery>` when it returns
nothing. The interface is named after the entity, then the action. Its request is nested in it.

> MyWiki.Modules.Blogs.Abstractions/Services/IBlogCreate.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MyWiki.Modules.Blogs.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Abstractions.Services;

/// <summary>Creates a blog. Two blogs cannot have the same title.</summary>
public interface IBlogCreate : IServiceAsync<IBlogCreate.Request, BlogServiceResponse>
{
    public sealed record Request(string Title, string Content);
}
```

A single value needs no request. Here are the other contracts, one file each:

```csharp
public interface IBlogGetById : IServiceAsync<Guid, BlogServiceResponse>;

public interface IBlogDeleteById : IServiceAsync<Guid>;

/// <summary>Changes a blog. It is a conflict when the blog changed since the version of the request.</summary>
public interface IBlogUpdate : IServiceAsync<IBlogUpdate.Request, BlogServiceResponse>
{
    public sealed record Request(Guid Id, string Title, string Content, uint Version);
}
```

They share one response:

> MyWiki.Modules.Blogs.Abstractions/Responses/BlogServiceResponse.cs

```csharp
namespace MyWiki.Modules.Blogs.Abstractions.Responses;

public sealed record BlogServiceResponse
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required string Content { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required uint Version { get; init; }
}
```

## The errors

An error is a stable code, never a text: the front translates it. The codes of a module start with
its id.

> MyWiki.Modules.Blogs.Contracts/BlogsErrors.cs

```csharp
namespace MyWiki.Modules.Blogs.Contracts;

public static class BlogsErrors
{
    public const string NotFound = $"{BlogsModule.Id}.not_found";
    public const string TitleTaken = $"{BlogsModule.Id}.title_taken";
}
```

A service creates the error that fits. The HTTP status comes from it:

| Method                           | Meaning                            | Status |
| -------------------------------- | ---------------------------------- | ------ |
| `ServiceErrorResponse.NotFound`  | The resource does not exist        | 404    |
| `ServiceErrorResponse.Conflict`  | The change conflicts with the data | 409    |
| `ServiceErrorResponse.Forbidden` | The caller is not allowed to do it | 403    |
| `ServiceErrorResponse.Invalid`   | The request is invalid             | 400    |

Each takes the code, and optional parameters the front can show.

## From the entity to the response

The projection tells EF Core which columns to read. The compiled version does the same on an entity
already in memory.

> MyWiki.Modules.Blogs.Services/ServiceProjections/BlogProjection.cs

```csharp
using System.Linq.Expressions;
using MyWiki.Domain.Models.Models;
using MyWiki.Modules.Blogs.Abstractions.Responses;

namespace MyWiki.Modules.Blogs.Services.ServiceProjections;

internal static class BlogProjection
{
    internal static readonly Expression<Func<Blog, BlogServiceResponse>> ToBlogServiceResponse = blog =>
        new BlogServiceResponse
        {
            Id = blog.Id,
            Title = blog.Title,
            Content = blog.Content,
            CreatedAt = blog.CreatedAt,
            Version = blog.Version
        };

    internal static readonly Func<Blog, BlogServiceResponse> ToBlogServiceResponseFunc =
        ToBlogServiceResponse.Compile();
}
```

## Read

> MyWiki.Modules.Blogs.Services/Services/BlogGetById.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyWiki.Domain.Models;
using MyWiki.Domain.Specifications.BlogSpecifications;
using MyWiki.Modules.Blogs.Abstractions.Responses;
using MyWiki.Modules.Blogs.Abstractions.Services;
using MyWiki.Modules.Blogs.Contracts;
using MyWiki.Modules.Blogs.Services.ServiceProjections;

namespace MyWiki.Modules.Blogs.Services.Services;

internal sealed class BlogGetById : IBlogGetById
{
    private readonly AppDbContext _db;

    public BlogGetById(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<BlogServiceResponse>> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var blog = await _db.Blogs
            .AsNoTracking()
            .Spec(new BlogHasIdSpec(id))
            .Select(BlogProjection.ToBlogServiceResponse)
            .FirstOrDefaultAsync(ct);

        if (blog is null)
            return ServiceErrorResponse.NotFound(BlogsErrors.NotFound);

        return blog;
    }
}
```

The value and the error are both returned as they are: C# converts them to `ServiceResponse`.

## Create

> MyWiki.Modules.Blogs.Services/Services/BlogCreate.cs

```csharp
using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyWiki.Domain.Models;
using MyWiki.Domain.Models.Models;
using MyWiki.Domain.Models.Models.Interface;
using MyWiki.Domain.Specifications.BlogSpecifications;
using MyWiki.Modules.Blogs.Abstractions.Responses;
using MyWiki.Modules.Blogs.Abstractions.Services;
using MyWiki.Modules.Blogs.Contracts;
using MyWiki.Modules.Blogs.Services.ServiceProjections;

namespace MyWiki.Modules.Blogs.Services.Services;

internal sealed class BlogCreate : IBlogCreate
{
    private readonly AppDbContext _db;

    public BlogCreate(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<BlogServiceResponse>> ExecuteAsync(
        IBlogCreate.Request query,
        CancellationToken ct = default)
    {
        if (await IsTitleTakenAsync(query.Title, ct))
            return TitleTaken(query.Title);

        var blog = new Blog
            {
                Title = query.Title,
                Content = query.Content
            }
            .SetCreatedAtData();

        _db.Blogs.Add(blog);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request took the title after the check
            if (await IsTitleTakenAsync(query.Title, ct))
                return TitleTaken(query.Title);

            throw;
        }

        return BlogProjection.ToBlogServiceResponseFunc(blog);
    }

    private static ServiceErrorResponse TitleTaken(string title)
    {
        return ServiceErrorResponse.Conflict(
            BlogsErrors.TitleTaken,
            new Dictionary<string, object?> { [nameof(Blog.Title)] = title });
    }

    private Task<bool> IsTitleTakenAsync(string title, CancellationToken ct)
    {
        return _db.Blogs
            .Spec(new BlogHasTitleSpec(title))
            .AnyAsync(ct);
    }
}
```

The title is checked first, to answer with a clear error. Two requests can still pass this check at
the same time: the unique index then refuses the second one, and the `catch` gives the same error.

## Update

`BlogUpdate` starts like the others. Its difference is the version: the caller sends the one it
read.

> MyWiki.Modules.Blogs.Services/Services/BlogUpdate.cs

```csharp
public async Task<ServiceResponse<BlogServiceResponse>> ExecuteAsync(
    IBlogUpdate.Request query,
    CancellationToken ct = default)
{
    var blog = await _db.Blogs
        .Spec(new BlogHasIdSpec(query.Id))
        .FirstOrDefaultAsync(ct);

    if (blog is null)
        return ServiceErrorResponse.NotFound(BlogsErrors.NotFound);

    if (await IsTitleTakenAsync(query, ct))
        return TitleTaken(query.Title);

    blog.Title = query.Title;
    blog.Content = query.Content;
    blog.SetUpdatedAtData();
    // The version read by the caller: saving is a conflict when the blog changed since
    _db.Entry(blog).Property(x => x.Version).OriginalValue = query.Version;

    try
    {
        await _db.SaveChangesAsync(ct);
    }
    catch (DbUpdateException exception) when (exception is not DbUpdateConcurrencyException)
    {
        // Another request took the title after the check
        if (await IsTitleTakenAsync(query, ct))
            return TitleTaken(query.Title);

        throw;
    }

    return BlogProjection.ToBlogServiceResponseFunc(blog);
}

private static ServiceErrorResponse TitleTaken(string title)
{
    return ServiceErrorResponse.Conflict(
        BlogsErrors.TitleTaken,
        new Dictionary<string, object?> { [nameof(Blog.Title)] = title });
}

private Task<bool> IsTitleTakenAsync(IBlogUpdate.Request query, CancellationToken ct)
{
    return _db.Blogs
        .Spec(new BlogHasTitleSpec(query.Title).And(new BlogHasIdSpec(query.Id).Not()))
        .AnyAsync(ct);
}
```

When someone else changed the blog since, the save throws a `DbUpdateConcurrencyException`. Let it
go through: the API answers 409 with the code `concurrency_conflict`.

## Delete

> MyWiki.Modules.Blogs.Services/Services/BlogDeleteById.cs

```csharp
public async Task<ServiceResponse> ExecuteAsync(Guid id, CancellationToken ct = default)
{
    var blog = await _db.Blogs
        .Spec(new BlogHasIdSpec(id))
        .FirstOrDefaultAsync(ct);

    if (blog is null)
        return ServiceErrorResponse.NotFound(BlogsErrors.NotFound);

    _db.Blogs.Remove(blog);

    await _db.SaveChangesAsync(ct);

    return new ServiceSuccessResponse();
}
```

A service without a value returns `ServiceSuccessResponse`.

## Register them

Nothing is found automatically: add each service to `AddBlogs`.

> MyWiki.Modules.Blogs.Services/Extensions/Extension.cs

```csharp
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;
using MyWiki.Modules.Blogs.Abstractions.Services;
using MyWiki.Modules.Blogs.Services.Services;

namespace MyWiki.Modules.Blogs.Services.Extensions;

public static class Extension
{
    extension(IModuleBuilder blogs)
    {
        /// <summary>Register the use cases of the module, and what they need from the host.</summary>
        public IModuleBuilder AddBlogs()
        {
            blogs.Services
                .AddScoped<IBlogGet, BlogGet>()
                .AddScoped<IBlogGetById, BlogGetById>()
                .AddScoped<IBlogSearch, BlogSearch>()
                .AddScoped<IBlogCreate, BlogCreate>()
                .AddScoped<IBlogUpdate, BlogUpdate>()
                .AddScoped<IBlogDeleteById, BlogDeleteById>();

            return blogs;
        }
    }
}
```

`BlogGet`, the paginated list, and `BlogSearch`, the search, are written in the
[next page](/trellis/back/module/endpoints). `AddBlogs` runs in the API and in the Worker, and only
when the module is active.

## Call another module

Inject the interface of its service, and reference its `Abstractions` project from yours. Then list
its id in `Requires`, in `BlogsModuleDefinition`: the host refuses to start without that module. To
use a module only when it is active, list it in `Optional` instead, see
[modules](/trellis/back/packages/modules).

## Cache

`UserGetById` and `UserGetPermissions` show how the native modules cache what each request reads.
Start without: see [caching](/trellis/back/packages/caching) when you need it.
