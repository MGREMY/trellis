using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using System.Linq.Expressions;

namespace Sandbox.Posts.Services;

internal static class PostProjection
{
    public static readonly Expression<Func<Post, PostServiceResponse>> ToResponse =
        x => new PostServiceResponse(x.Id, x.BlogId, x.Title, x.PublishedAt);

    public static readonly Func<Post, PostServiceResponse> ToResponseFunc = ToResponse.Compile();
}
