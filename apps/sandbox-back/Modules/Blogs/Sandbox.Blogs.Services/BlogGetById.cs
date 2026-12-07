using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Contracts;
using Sandbox.Domain;
using Sandbox.Domain.Blogs;
using Sandbox.Posts.Abstractions;

namespace Sandbox.Blogs.Services;

internal sealed class BlogGetById : IBlogGetById
{
    private readonly AppDbContext _db;
    private readonly IOptionalService<IPostCountByBlogs> _postCounts;

    public BlogGetById(AppDbContext db, IOptionalService<IPostCountByBlogs> postCounts)
    {
        _db = db;
        _postCounts = postCounts;
    }

    public async Task<ServiceResponse<BlogServiceResponse>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        return await _db.Blogs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == query, ct) is { } blog
            ? await _postCounts.ToResponseAsync(blog, ct)
            : ServiceErrorResponse.NotFound(BlogsErrors.NotFound);
    }
}
