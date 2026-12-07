using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Contracts;
using Sandbox.Domain;
using Sandbox.Domain.Blogs;
using Sandbox.Posts.Abstractions;

namespace Sandbox.Blogs.Services;

internal sealed class BlogUpdate : IBlogUpdate
{
    private readonly AppDbContext _db;
    private readonly IOptionalService<IPostCountByBlogs> _postCounts;

    public BlogUpdate(AppDbContext db, IOptionalService<IPostCountByBlogs> postCounts)
    {
        _db = db;
        _postCounts = postCounts;
    }

    public async Task<ServiceResponse<BlogServiceResponse>> ExecuteAsync(IBlogUpdate.Request query, CancellationToken ct = default)
    {
        if (await _db.Blogs.FirstOrDefaultAsync(x => x.Id == query.Id, ct) is not { } blog)
            return ServiceErrorResponse.NotFound(BlogsErrors.NotFound);

        if (await IsTakenAsync(query, ct)) return NameTaken(query.Name);

        blog.Name = query.Name;
        blog.Description = query.Description;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception is not DbUpdateConcurrencyException)
        {
            // Another request took the name after the check
            if (await IsTakenAsync(query, ct)) return NameTaken(query.Name);

            throw;
        }

        return await _postCounts.ToResponseAsync(blog, ct);
    }

    private static ServiceErrorResponse NameTaken(string name)
    {
        return ServiceErrorResponse.Conflict(BlogsErrors.NameTaken, new Dictionary<string, object?> { ["name"] = name });
    }

    private Task<bool> IsTakenAsync(IBlogUpdate.Request query, CancellationToken ct)
    {
        return _db.Blogs.AnyAsync(x => x.Name == query.Name && x.Id != query.Id, ct);
    }
}
