using MGremy.Platform.Abstractions.Services;
using Sandbox.Blogs.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Services;

internal static class BlogLookup
{
    extension(IBlogGetById blogs)
    {
        /// <summary>Reads a blog. One that does not exist is an error of this module: its caller asked for posts.</summary>
        public async Task<ServiceResponse<BlogServiceResponse>> FindAsync(Guid blogId, CancellationToken ct)
        {
            return await blogs.ExecuteAsync(blogId, ct) switch
            {
                ServiceErrorResponse and NotFoundError => ServiceErrorResponse.NotFound(PostsErrors.BlogNotFound),
                ServiceErrorResponse error => error,
                BlogServiceResponse blog => blog,
            };
        }
    }
}
