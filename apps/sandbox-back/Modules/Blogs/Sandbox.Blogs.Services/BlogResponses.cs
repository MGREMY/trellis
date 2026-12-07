using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Sandbox.Blogs.Abstractions;
using Sandbox.Domain.Blogs;
using Sandbox.Posts.Abstractions;

namespace Sandbox.Blogs.Services;

internal static class BlogResponses
{
    extension(IOptionalService<IPostCountByBlogs> postCounts)
    {
        /// <summary>Builds the responses, with the number of posts when their module is active.</summary>
        public async Task<ServiceResponse<BlogServiceResponse[]>> ToResponsesAsync(IReadOnlyCollection<Blog> blogs, CancellationToken ct)
        {
            IReadOnlyDictionary<Guid, int>? counts = null;
            if (postCounts.TryGet(out var service))
                switch (await service.ExecuteAsync(blogs.Select(x => x.Id).ToArray(), ct))
                {
                    case ServiceErrorResponse error:
                        return error;
                    case IReadOnlyDictionary<Guid, int> found:
                        counts = found;
                        break;
                }

            return blogs
                .Select(x => new BlogServiceResponse(
                    x.Id, x.Name, x.Description, x.CreatedAt, x.CreatedBy, counts?.GetValueOrDefault(x.Id)))
                .ToArray();
        }

        public async Task<ServiceResponse<BlogServiceResponse>> ToResponseAsync(Blog blog, CancellationToken ct)
        {
            return await postCounts.ToResponsesAsync([blog], ct) switch
            {
                ServiceErrorResponse error => error,
                BlogServiceResponse[] responses => responses[0],
            };
        }
    }
}
