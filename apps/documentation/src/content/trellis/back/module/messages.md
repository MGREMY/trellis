---
name: Messages and notifications
order: 6
---

# Messages and notifications

A message leaves some work to the Worker, after the request is answered. In this page, creating a
blog publishes a message, and the Worker then notifies the user.

## Write the message

A message is a record, in the `Contracts` of its module. An event is named after what happened, in
the past.

> MyWiki.Modules.Blogs.Contracts/BlogCreated.cs

```csharp
namespace MyWiki.Modules.Blogs.Contracts;

/// <summary>Event: a blog was created.</summary>
public sealed record BlogCreated(Guid BlogId, string Title);
```

Its name is also the one of its queue: do not rename it once it is in production.

## Publish it

Reference the messaging package from the services:

> MyWiki.Modules.Blogs.Services/MyWiki.Modules.Blogs.Services.csproj

```xml
<PackageReference Include="MGremy.Platform.Messaging.Abstractions"/>
```

Then inject `IMessageBus` in `BlogCreate`, and publish before the save:

> MyWiki.Modules.Blogs.Services/Services/BlogCreate.cs

```csharp
private readonly AppDbContext _db;
private readonly IMessageBus _messageBus;

public BlogCreate(AppDbContext db, IMessageBus messageBus)
{
    _db = db;
    _messageBus = messageBus;
}
```

```csharp
_db.Blogs.Add(blog);
await _messageBus.PublishOnSaveAsync(BlogsModule.Id, new BlogCreated(blog.Id, blog.Title), ct);
```

The message is saved by the `SaveChangesAsync` that follows: if the save fails, there is no message.
The `using` to add is `MGremy.Platform.Messaging.Abstractions`.

Publish after `Add`: this is what gives the blog its id.

## Create the Consumers project

The handlers are in a project of their own, `Consumers`, which only the Worker uses. The template
does not create it, since many modules have no message. Create the folder and this file:

> Src/Modules/Blogs/MyWiki.Modules.Blogs.Consumers/MyWiki.Modules.Blogs.Consumers.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">

    <!-- The messages the module handles, and its schedules. Only the Worker references this project -->
    <ItemGroup>
        <ProjectReference Include="..\..\..\Domain\MyWiki.Domain.Models\MyWiki.Domain.Models.csproj"/>
        <ProjectReference Include="..\..\Notifications\MyWiki.Modules.Notifications.Abstractions\MyWiki.Modules.Notifications.Abstractions.csproj"/>
        <ProjectReference Include="..\MyWiki.Modules.Blogs.Contracts\MyWiki.Modules.Blogs.Contracts.csproj"/>
    </ItemGroup>

    <ItemGroup>
        <PackageReference Include="MGremy.Platform.Messaging.Abstractions"/>
    </ItemGroup>

</Project>
```

Add it to the solution, and reference it from the Worker:

```bash
dotnet sln add --include-references false -s Src/Modules/Blogs Src/Modules/Blogs/MyWiki.Modules.Blogs.Consumers
dotnet add Src/Host/MyWiki.Host.Worker reference Src/Modules/Blogs/MyWiki.Modules.Blogs.Consumers
```

## Handle it and notify the user

The handler sends the notification with `INotificationPublisher`, the service of the native module:

> MyWiki.Modules.Blogs.Consumers/Handlers/BlogCreatedHandler.cs

```csharp
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Messaging.Abstractions;
using MyWiki.Domain.Models;
using MyWiki.Modules.Blogs.Contracts;
using MyWiki.Modules.Notifications.Abstractions.Services;

namespace MyWiki.Modules.Blogs.Consumers.Handlers;

/// <summary>
///     Tells the user who created a blog that it is online.
/// </summary>
internal sealed class BlogCreatedHandler : IMessageHandler<BlogCreated>
{
    private readonly ICurrentActor _currentActor;
    private readonly AppDbContext _db;
    private readonly INotificationPublisher _notificationPublisher;

    public BlogCreatedHandler(
        AppDbContext db,
        ICurrentActor currentActor,
        INotificationPublisher notificationPublisher)
    {
        _db = db;
        _currentActor = currentActor;
        _notificationPublisher = notificationPublisher;
    }

    public async Task HandleAsync(BlogCreated message, CancellationToken ct)
    {
        // The user of the request that published the message
        if (await _currentActor.GetAsync(ct) is not UserActor user)
            return;

        await _notificationPublisher.PublishToUserAsync(
            userId: user.UserId,
            module: BlogsModule.Id,
            type: "blog-created",
            payload: new { blogId = message.BlogId, title = message.Title },
            ct: ct);

        await _db.SaveChangesAsync(ct);
    }
}
```

- The current actor of a handler is the one who published the message: here the user who created the
  blog.
- `type` is the kind of notification, in kebab-case. `payload` holds data, never a text: the front
  writes the sentence, in the language of the user.
- The notification is sent by `SaveChangesAsync`. Without this call, nothing leaves.
- `persistent: false` pushes the notification once, without storing it.

A handler that fails runs again from the start: an email it already sent is sent twice.

`INotificationPublisher` also works in a service of the API.

## Require the module Notifications

`Blogs` now needs another module. Reference its `Contracts` from the `Abstractions` of `Blogs`:

> MyWiki.Modules.Blogs.Abstractions/MyWiki.Modules.Blogs.Abstractions.csproj

```xml
<ProjectReference Include="..\..\Notifications\MyWiki.Modules.Notifications.Contracts\MyWiki.Modules.Notifications.Contracts.csproj"/>
```

and list it in the definition:

> MyWiki.Modules.Blogs.Abstractions/BlogsModuleDefinition.cs

```csharp
using MGremy.Platform.Abstractions.Modules;
using MyWiki.Modules.Blogs.Contracts;
using MyWiki.Modules.Notifications.Contracts;

namespace MyWiki.Modules.Blogs.Abstractions;

public sealed class BlogsModuleDefinition : IModuleDefinition
{
    public string Id => BlogsModule.Id;
    public IReadOnlyList<string> Requires => [NotificationsModule.Id];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => BlogsPermissions.All;
}
```

## A scheduled task

A task that runs at a given time is also a message: a command that the module sends to itself. This
one deletes every night the blogs left empty for 30 days.

> MyWiki.Modules.Blogs.Contracts/PurgeEmptyBlogs.cs

```csharp
namespace MyWiki.Modules.Blogs.Contracts;

/// <summary>Command: deletes the blogs left without content.</summary>
public sealed record PurgeEmptyBlogs;
```

> MyWiki.Modules.Blogs.Consumers/Handlers/PurgeEmptyBlogsHandler.cs

```csharp
using MGremy.Platform.Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using MyWiki.Domain.Models;
using MyWiki.Modules.Blogs.Contracts;

namespace MyWiki.Modules.Blogs.Consumers.Handlers;

/// <summary>
///     Deletes the blogs created more than 30 days ago and still without content.
/// </summary>
internal sealed class PurgeEmptyBlogsHandler : IMessageHandler<PurgeEmptyBlogs>
{
    private readonly AppDbContext _db;

    public PurgeEmptyBlogsHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(PurgeEmptyBlogs message, CancellationToken ct)
    {
        var limit = DateTimeOffset.UtcNow.AddDays(-30);

        await _db.Blogs
            .Where(x => x.Content == "" && x.CreatedAt < limit)
            .ExecuteDeleteAsync(ct);
    }
}
```

## Register the handlers

> MyWiki.Modules.Blogs.Consumers/Extensions/Extension.cs

```csharp
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using MyWiki.Modules.Blogs.Consumers.Handlers;
using MyWiki.Modules.Blogs.Contracts;

namespace MyWiki.Modules.Blogs.Consumers.Extensions;

public static class Extension
{
    extension(IModuleBuilder blogs)
    {
        /// <summary>Register the handlers of the messages the module receives, and the ones it sends on a schedule.</summary>
        public IModuleBuilder AddBlogsConsumers()
        {
            return blogs
                .AddConsumers(consumers => consumers
                    .Handle<BlogCreated, BlogCreatedHandler>(BlogsModule.Id)
                    .Handle<PurgeEmptyBlogs, PurgeEmptyBlogsHandler>(BlogsModule.Id))
                .AddSchedules(schedules => schedules.Send<PurgeEmptyBlogs>("0 4 * * *"));
        }
    }
}
```

The id given to `Handle` is the module that owns the message. To handle a message of another module,
give the id of that module and reference its `Contracts`, as `Roles` does with `UserDeleted`.

The schedule is a cron of five fields, in UTC: here, every day at 4:00. The configuration of the
Worker can [change it](/trellis/back/application/configuration).

Last, add the handlers to the declaration of the module in the Worker:

> Src/Host/MyWiki.Host.Worker/Program.cs

```csharp
using MyWiki.Modules.Blogs.Consumers.Extensions;
```

```csharp
builder.AddModules(modules => modules
    .Module<BlogsModuleDefinition>(blogs => blogs.AddBlogs().AddBlogsConsumers())
    // ... the other modules
```

## On the front

The browser receives the notification from the hub, with its module (`blogs`), its type and its
payload. The front module gives it a text, see the [front modules](/trellis/front/packages/modules).

Retries, error queues and the other options are in [messaging](/trellis/back/packages/messaging),
and the schedules in [scheduling](/trellis/back/packages/scheduling).
