# Caching

> **Read this when** you read from or write to the cache of a module, or change the cache engine.

Each module has its own cache: its keys and its tags cannot collide with the ones of another module,
and clearing it leaves the others alone. The module sees `ICacheService` only; the host chooses the
engine ([domains](domains.md)).

| Package                                     | Content                                                                          |
| ------------------------------------------- | -------------------------------------------------------------------------------- |
| `MGremy.Platform.Caching.Abstractions`      | `ICacheService`, `module.AddCache()`, `services.AddCaching(...)`, `ICacheEngine` |
| `MGremy.Platform.Caching.FusionCache`       | `UseFusionCache()`: one FusionCache per module, in memory (L1)                   |
| `MGremy.Platform.Caching.FusionCache.Redis` | `WithRedis(...)`: Redis as the distributed cache (L2) and the backplane          |

## Host

```csharp
builder.Services.AddCaching(c => c
    .UseFusionCache(o => o.Duration = TimeSpan.FromMinutes(10))
    .WithRedis(o => o.ConnectionString = builder.Configuration.GetConnectionString("redis")!));
```

- `UseFusionCache` alone: a memory cache per instance. Enough for a single instance, or for tests.
- `WithRedis` adds the distributed cache shared by every instance, and the backplane that removes an
  entry from the memory cache of every instance when one of them changes it.
- `FusionCacheOption.Duration`: how long an entry lives (5 minutes by default).
- `UseFusionCache` uses any `IDistributedCache` or FusionCache backplane the host registers, in any
  order: `WithRedis` is one of them. The `MemoryDistributedCache` that ASP.NET Core registers for
  its sessions is ignored: it is not shared.

## Module

```csharp
blogs.AddCache();

internal sealed class GetBlog : IGetBlog
{
    private readonly ICacheService _cache;
    private readonly AppDbContext _db;

    public GetBlog(AppDbContext db, [FromKeyedServices(BlogsModule.Id)] ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<ServiceResponse<BlogModel>> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var blog = await _cache.GetOrSetAsync(
            $"blog:{id}",
            token => new ValueTask<BlogModel?>(_db.Blogs.Where(x => x.Id == id).Select(BlogProjection.Model).FirstOrDefaultAsync(token)),
            tags: [$"blog:{id}"],
            ct);

        return blog is null ? ServiceErrorResponse.NotFound(BlogsErrors.NotFound) : blog;
    }
}
```

| Method             | Does                                                                       |
| ------------------ | -------------------------------------------------------------------------- |
| `TryGetAsync`      | reads an entry: `CacheResult.HasValue` tells a miss from a cached `null`   |
| `GetOrSetAsync`    | reads, or runs the factory once per key and instance and stores its result |
| `SetAsync`         | writes an entry, with its tags                                             |
| `RemoveAsync`      | removes an entry                                                           |
| `RemoveByTagAsync` | removes every entry with the tag                                           |
| `Clear`            | removes every entry of the module                                          |

## Rules

- A key always stores the same type.
- Never cache an EF Core entity: cache a model built with a projection. An entity drags its lazy
  proxies and its context.
- `GetOrSetAsync` caches a `null` too: the code that creates the data overwrites the key with
  `SetAsync`, or removes it.
- The entries are serialized in JSON (fields included, so tuples work) in the distributed cache.
  Register another `IFusionCacheSerializer` to change it.
- In Redis, the keys of a module are prefixed with `{id}:`.

## Pitfalls

- A module calling `AddCache()` in a host without `AddCaching` stops the start, naming the modules.
- A change in the memory cache reaches the other instances through the backplane only:
  `UseFusionCache` without `WithRedis` on several instances serves stale entries until they expire.
