using MGremy.Platform.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Contracts;
using Sandbox.Domain;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Consumers;

/// <summary>Prepares the first draft of a new blog.</summary>
internal sealed class BlogCreatedHandler : IMessageHandler<BlogCreated>
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _time;

    public BlogCreatedHandler(AppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task HandleAsync(BlogCreated message, CancellationToken ct)
    {
        _db.Posts.Add(new Post { BlogId = message.BlogId, Title = $"Welcome to {message.Name}", CreatedAt = _time.GetUtcNow() });
        await _db.SaveChangesAsync(ct);
    }
}
