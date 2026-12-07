using Sandbox.Posts.Abstractions;

namespace Sandbox.Blogs.Endpoints;

/// <param name="PublishedAt">Null for a draft.</param>
public sealed record BlogPostApiResponse(Guid Id, Guid BlogId, string Title, DateTimeOffset? PublishedAt)
{
    internal static BlogPostApiResponse From(PostServiceResponse post)
    {
        return new BlogPostApiResponse(post.Id, post.BlogId, post.Title, post.PublishedAt);
    }
}
