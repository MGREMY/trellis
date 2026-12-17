# Realtime

> **Read this when** you broadcast a signal to every running instance, or change the realtime
> engine.

A realtime signal is a short message broadcast to every running instance: a change to push to the
browsers connected to another instance, a local state to drop everywhere. It is not stored: an
instance that is not subscribed when the signal is published never receives it. For a message that
must be handled, use the messaging ([messaging](messaging.md)).

| Package                                 | Content                                        |
| --------------------------------------- | ---------------------------------------------- |
| `MGremy.Platform.Realtime.Abstractions` | `IRealtimeSignal`, `services.AddRealtime(...)` |
| `MGremy.Platform.Realtime.Redis`        | `UseRedis(...)`: Redis publish/subscribe       |

`MGremy.Platform.Realtime.Abstractions` is the only domain contract that depends on nothing: the
signals are not tied to a module.

## Host

```csharp
builder.Services.AddRealtime(r => r.UseRedis(o => o.ConnectionString = builder.Configuration.GetConnectionString("redis")!));
```

`AddRealtime` throws when called twice or without an engine. The Redis engine opens its own
connection when the first signal is published or listened to, and tries again on the next use when
that connection failed.

## Use

```csharp
// Every instance: listen, and stop by disposing the subscription
await using var subscription = await signal.SubscribeAsync("blogs.changed", async payload => await hub.NotifyAsync(payload), ct);

// Any instance: broadcast
await signal.PublishAsync("blogs.changed", blogId.ToString(), ct);
```

- The channels are global, shared by the whole application: prefix them with the module id
  (`{id}.{kebab}`, like the messages) to keep them apart.
- The payload is a string: serialize what it carries.
- The callbacks of one subscription run one after the other. A callback that throws is logged and
  the subscription goes on.
- Disposing a subscription leaves the other subscriptions of the channel subscribed.

## Pitfalls

- A signal published before an instance subscribes is lost: never use it for something that must
  happen.
- A host without `AddRealtime` cannot resolve `IRealtimeSignal`: there is no startup check, since no
  module declares that it uses it.
