using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Common;
using Sandbox.Domain;
using Sandbox.Domain.Common;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Services;

[PaginationHandlerFor<Post>]
internal sealed class PostList : IPostList
{
    private readonly AppDbContext _db;

    public PostList(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<PaginationResponse<PostServiceResponse>>> ExecuteAsync(
        PaginationRequest query,
        CancellationToken ct = default)
    {
        return await _db.Posts
            // The pages would overlap without an order; the one of the request replaces it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .Select(PostProjection.ToResponse)
            .ToPageAsync(query, countAsync, ct);
    }
}
