using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Domain;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Services;

internal sealed class PostCreate : IPostCreate
{
    private readonly AppDbContext _db;
    private readonly IBlogGetById _blogs;
    private readonly TimeProvider _time;

    public PostCreate(
        AppDbContext db,
        IBlogGetById blogs,
        TimeProvider time)
    {
        _db = db;
        _blogs = blogs;
        _time = time;
    }

    public async Task<ServiceResponse<PostServiceResponse>> ExecuteAsync(IPostCreate.Request query, CancellationToken ct = default)
    {
        if (await _blogs.FindAsync(query.BlogId, ct) is ServiceErrorResponse error) return error;

        var post = new Post { BlogId = query.BlogId, Title = query.Title, CreatedAt = _time.GetUtcNow() };
        _db.Posts.Add(post);
        await _db.SaveChangesAsync(ct);

        return PostProjection.ToResponseFunc(post);
    }
}
