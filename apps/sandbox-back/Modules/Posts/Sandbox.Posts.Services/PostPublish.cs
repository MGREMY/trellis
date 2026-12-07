using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Domain;
using Sandbox.Domain.Posts;
using Sandbox.Notifications.Abstractions;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Services;

internal sealed class PostPublish : IPostPublish
{
    private readonly AppDbContext _db;
    private readonly IBlogGetById _blogs;
    private readonly INotificationPublisher _notifications;
    private readonly TimeProvider _time;

    public PostPublish(
        AppDbContext db,
        IBlogGetById blogs,
        INotificationPublisher notifications,
        TimeProvider time)
    {
        _db = db;
        _blogs = blogs;
        _notifications = notifications;
        _time = time;
    }

    public async Task<ServiceResponse<PostServiceResponse>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        if (await _db.Posts.FirstOrDefaultAsync(x => x.Id == query, ct) is not { } post)
            return ServiceErrorResponse.NotFound(PostsErrors.NotFound);

        if (post.PublishedAt is null)
        {
            switch (await _blogs.FindAsync(post.BlogId, ct))
            {
                case ServiceErrorResponse error:
                    return error;
                case BlogServiceResponse { CreatedBy: { } owner }:
                    await _notifications.PublishToUserAsync(
                        owner, PostsModule.Id, "post-published", new { post.BlogId, post.Title }, ct: ct);
                    break;
            }

            post.PublishedAt = _time.GetUtcNow();
            await _db.SaveChangesAsync(ct);
        }

        return PostProjection.ToResponseFunc(post);
    }
}
