using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Domain;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Services;

internal sealed class PostListByBlog : IPostListByBlog
{
    private readonly AppDbContext _db;
    private readonly IBlogGetById _blogs;

    public PostListByBlog(AppDbContext db, IBlogGetById blogs)
    {
        _db = db;
        _blogs = blogs;
    }

    public async Task<ServiceResponse<PostServiceResponse[]>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        if (await _blogs.FindAsync(query, ct) is ServiceErrorResponse error) return error;

        return await _db.Posts
            .Where(x => x.BlogId == query)
            .OrderBy(x => x.CreatedAt)
            .Select(PostProjection.ToResponse)
            .ToArrayAsync(ct);
    }
}
