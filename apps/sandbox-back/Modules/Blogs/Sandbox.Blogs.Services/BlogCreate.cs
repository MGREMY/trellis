using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Contracts;
using Sandbox.Domain;
using Sandbox.Domain.Blogs;
using Sandbox.Notifications.Abstractions;
using Sandbox.Posts.Abstractions;

namespace Sandbox.Blogs.Services;

internal sealed class BlogCreate : IBlogCreate
{
    private readonly AppDbContext _db;
    private readonly ICurrentActor _actor;
    private readonly IMessageBus _bus;
    private readonly INotificationPublisher _notifications;
    private readonly TimeProvider _time;
    private readonly IOptionalService<IPostCountByBlogs> _postCounts;

    public BlogCreate(
        AppDbContext db,
        ICurrentActor actor,
        IMessageBus bus,
        INotificationPublisher notifications,
        TimeProvider time,
        IOptionalService<IPostCountByBlogs> postCounts)
    {
        _db = db;
        _actor = actor;
        _bus = bus;
        _notifications = notifications;
        _time = time;
        _postCounts = postCounts;
    }

    public async Task<ServiceResponse<BlogServiceResponse>> ExecuteAsync(IBlogCreate.Request query, CancellationToken ct = default)
    {
        if (await IsTakenAsync(query.Name, ct)) return NameTaken(query.Name);

        var blog = new Blog
        {
            Id = Guid.CreateVersion7(),
            Name = query.Name,
            Description = query.Description,
            CreatedAt = _time.GetUtcNow(),
            CreatedBy = await _actor.GetAsync(ct) switch
            {
                UserActor user => user.UserId,
                SystemActor or AnonymousActor => null,
            },
        };
        _db.Blogs.Add(blog);
        await _bus.PublishAsync(new BlogCreated(blog.Id, blog.Name), ct);
        if (blog.CreatedBy is { } userId)
            await _notifications.PublishToUserAsync(userId, BlogsModule.Id, "blog-created", new { BlogId = blog.Id, blog.Name }, ct: ct);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception is not DbUpdateConcurrencyException)
        {
            // Another request took the name after the check
            if (await IsTakenAsync(query.Name, ct)) return NameTaken(query.Name);

            throw;
        }

        return await _postCounts.ToResponseAsync(blog, ct);
    }

    private static ServiceErrorResponse NameTaken(string name)
    {
        return ServiceErrorResponse.Conflict(BlogsErrors.NameTaken, new Dictionary<string, object?> { ["name"] = name });
    }

    private Task<bool> IsTakenAsync(string name, CancellationToken ct)
    {
        return _db.Blogs.AnyAsync(x => x.Name == name, ct);
    }
}
