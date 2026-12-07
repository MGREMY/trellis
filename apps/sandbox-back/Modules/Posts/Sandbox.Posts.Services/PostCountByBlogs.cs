using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Services;

internal sealed class PostCountByBlogs : IPostCountByBlogs
{
    private readonly AppDbContext _db;

    public PostCountByBlogs(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<IReadOnlyDictionary<Guid, int>>> ExecuteAsync(
        IReadOnlyCollection<Guid> query,
        CancellationToken ct = default)
    {
        return await _db.Posts
            .Where(x => query.Contains(x.BlogId))
            .GroupBy(x => x.BlogId)
            .ToDictionaryAsync(x => x.Key, x => x.Count(), ct);
    }
}
