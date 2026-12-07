using MGremy.Pagination;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Contracts;
using Sandbox.Common;
using Sandbox.Domain;
using Sandbox.Domain.Blogs;
using Sandbox.Domain.Common;
using Sandbox.Posts.Abstractions;

namespace Sandbox.Blogs.Services;

[PaginationHandlerFor<Blog>]
internal sealed class BlogList : IBlogList
{
    private readonly AppDbContext _db;
    private readonly IOptionalService<IPostCountByBlogs> _postCounts;

    public BlogList(AppDbContext db, IOptionalService<IPostCountByBlogs> postCounts)
    {
        _db = db;
        _postCounts = postCounts;
    }

    public async Task<ServiceResponse<PaginationResponse<BlogServiceResponse>>> ExecuteAsync(
        PaginationRequest query,
        CancellationToken ct = default)
    {
        var page = await _db.Blogs
            .AsNoTracking()
            // The pages would overlap without an order; the one of the request replaces it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .ToPageAsync(query, countAsync, ct);

        return await _postCounts.ToResponsesAsync(page.Data, ct) switch
        {
            ServiceErrorResponse error => error,
            BlogServiceResponse[] blogs => new PaginationResponse<BlogServiceResponse>(
                page.PageNumber, page.PageSize, page.HasNextPage, page.HasPreviousPage, page.TotalPages, blogs),
        };
    }
}
