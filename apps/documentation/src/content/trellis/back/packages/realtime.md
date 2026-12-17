---
name: Realtime
order: 6
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/Realtime'
---

# Realtime

A signal is a short text broadcast to every running instance, such as "this blog changed". It is not
stored: use [messages](/trellis/back/packages/messaging) for what must be handled.

## In a module

There is nothing to declare: the module references **MGremy.Platform.Realtime.Abstractions** and
injects `IRealtimeSignal`.

The channels are shared by the whole application: start their names with the id of the module.

```csharp
public sealed class BlogSignals
{
    public const string Changed = "blogs.changed";

    private readonly IRealtimeSignal _signal;

    public BlogSignals(IRealtimeSignal signal)
    {
        _signal = signal;
    }

    public Task NotifyAsync(Guid blogId, CancellationToken ct)
    {
        return _signal.PublishAsync(Changed, blogId.ToString(), ct);
    }
}
```

`SubscribeAsync` listens to a channel until its result is disposed. It is usually held by a hosted
service, which also tries again when Redis is not reachable yet:

```csharp
using MGremy.Platform.Realtime.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

internal sealed class BlogsListener : BackgroundService
{
    private readonly ILogger<BlogsListener> _logger;
    private readonly IRealtimeSignal _signal;

    public BlogsListener(IRealtimeSignal signal, ILogger<BlogsListener> logger)
    {
        _signal = signal;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var subscription = await _signal.SubscribeAsync(
                    BlogSignals.Changed,
                    OnChangedAsync,
                    stoppingToken);

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(e, "Redis is not reachable: trying again");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private Task OnChangedAsync(string blogId)
    {
        _logger.LogInformation("The blog {BlogId} changed", blogId);

        return Task.CompletedTask;
    }
}
```

## In a host

With **MGremy.Platform.Realtime.Redis**:

```csharp
using MGremy.Platform.Realtime.Abstractions.Extensions;
using MGremy.Platform.Realtime.Redis.Extensions;

builder.Services.AddRealtime(r => r
    .UseRedis(o => o.ConnectionString = builder.Configuration.GetConnectionString("redis")!));
```

| Option                                 | Default  | Role                                                 |
| -------------------------------------- | -------- | ---------------------------------------------------- |
| `RedisRealtimeOption.ConnectionString` | Required | Connection string of Redis, such as `localhost:6379` |

`AddRealtime` is called once, with an engine. The connection is its own, separate from the one of
the [cache](/trellis/back/packages/caching). It opens at the first use; when it fails, the next use
tries again.

## Guarantees and limits

- Every subscriber of every instance receives the signal, the instance that published it included.
- An instance that is not subscribed when a signal is published never receives it.
- A subscription handles its signals one after the other.
- A callback that throws is logged, and the subscription goes on.
- The payload is text: serialize what it carries.
- No startup check tells that a module needs `AddRealtime`: without it, `IRealtimeSignal` cannot be
  resolved.
