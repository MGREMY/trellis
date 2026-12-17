---
name: Caching
order: 4
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/Caching'
---

# Caching

Each module has its own cache: its keys and its tags never collide with the ones of another module.
The host chooses the engine, FusionCache, in memory or shared through Redis.

## In a module

The module references **MGremy.Platform.Caching.Abstractions** and declares its cache in its
registration:

```csharp
blogs.AddCache();
```

It injects `ICacheService` with its id as key:

```csharp
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

internal sealed class GetBlog : IGetBlog
{
    private readonly ICacheService _cache;
    private readonly AppDbContext _db;

    public GetBlog(AppDbContext db, [FromKeyedServices(BlogsModule.Id)] ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<ServiceResponse<BlogModel>> ExecuteAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var blog = await _cache.GetOrSetAsync(
            $"blog:{id}",
            async token => await _db.Blogs
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new BlogModel(x.Id, x.Title))
                .FirstOrDefaultAsync(token),
            tags: ["blogs"],
            ct);

        return blog is null ? ServiceErrorResponse.NotFound(BlogsErrors.NotFound) : blog;
    }
}
```

| Method             | Does                                                       |
| ------------------ | ---------------------------------------------------------- |
| `GetOrSetAsync`    | Reads the entry, or runs the factory and stores its result |
| `TryGetAsync`      | Reads the entry; `HasValue` is `false` when it is missing  |
| `SetAsync`         | Writes the entry, replacing the previous one               |
| `RemoveAsync`      | Removes the entry, nothing when it is missing              |
| `RemoveByTagAsync` | Removes the entries of the module with the tag             |
| `Clear`            | Removes every entry of the module                          |

```csharp
public sealed class BlogCache
{
    private readonly ICacheService _cache;

    public BlogCache([FromKeyedServices(BlogsModule.Id)] ICacheService cache)
    {
        _cache = cache;
    }

    public async Task RenameAsync(BlogModel blog, CancellationToken ct)
    {
        await _cache.SetAsync($"blog:{blog.Id}", blog, tags: ["blogs"], ct);
    }

    public async Task<bool> IsCachedAsync(Guid id, CancellationToken ct)
    {
        var cached = await _cache.TryGetAsync<BlogModel?>($"blog:{id}", ct);

        return cached.HasValue;
    }

    public async Task ForgetAllAsync(CancellationToken ct)
    {
        await _cache.RemoveByTagAsync("blogs", ct);
    }
}
```

## In a host

With **MGremy.Platform.Caching.FusionCache**, the cache is in the memory of each instance:

```csharp
builder.Services.AddCaching(c => c.UseFusionCache());
```

With **MGremy.Platform.Caching.FusionCache.Redis**, the entries are also in Redis, and a change made
by an instance reaches the memory of the others:

```csharp
using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Caching.FusionCache.Extensions;
using MGremy.Platform.Caching.FusionCache.Redis.Extensions;

builder.Services.AddCaching(c => c
    .UseFusionCache(o => o.Duration = TimeSpan.FromMinutes(10))
    .WithRedis(o => o.ConnectionString = builder.Configuration.GetConnectionString("redis")!));
```

| Option                         | Default   | Role                                                 |
| ------------------------------ | --------- | ---------------------------------------------------- |
| `FusionCacheOption.Duration`   | 5 minutes | How long an entry lives, for every module            |
| `RedisOption.ConnectionString` | Required  | Connection string of Redis, such as `localhost:6379` |

A wrong option stops the start. So does a module that has a cache in a host without `AddCaching`.
`AddCaching` is called once, with an engine.

`WithRedis` registers an `IDistributedCache` and a FusionCache backplane. Any other implementation
of these two works the same way with `UseFusionCache`.

## Guarantees and limits

- Concurrent calls of `GetOrSetAsync` for one key run the factory once per instance, not once for
  all of them.
- `GetOrSetAsync` also caches a `null`. The code that creates the data writes or removes the key.
- Several instances need Redis: with the memory only, an instance keeps its old value until it
  expires.
- All the entries have the same duration: it cannot be changed for one of them.
- A key always stores the same type.
- Cache a model, never an EF Core entity.
- In Redis, the keys start with the id of the module (`blogs:`) and the values are in JSON, fields
  included. Register another `IFusionCacheSerializer` to change the format.
