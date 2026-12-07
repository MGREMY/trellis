using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Sandbox.Common;
using Sandbox.Common.Http;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Endpoints;

public static class PostsEndpoints
{
    extension(ModuleEndpointRouteBuilder endpoints)
    {
        public void MapPostsEndpoints()
        {
            var api = endpoints.MapGroup(string.Empty).HasApiVersion(1.0);

            api.MapMethods(string.Empty, ["QUERY"], ListAsync)
                .RequirePermission(PostsPermissions.Read)
                .Produces<PaginationResponse<PostApiResponse>>();
            api.MapGet(string.Empty, ListByBlogAsync).RequirePermission(PostsPermissions.Read).Produces<PostApiResponse[]>();
            api.MapPost(string.Empty, CreateAsync)
                .RequirePermission(PostsPermissions.Write)
                .Produces<PostApiResponse>(StatusCodes.Status201Created);
            api.MapPost("/{id:guid}/publish", PublishAsync).RequirePermission(PostsPermissions.Write).Produces<PostApiResponse>();
        }
    }

    private static async Task<IResult> ListAsync(PaginationApiRequest request, IPostList service, CancellationToken ct)
    {
        return await service.ExecuteAsync(request.ToServiceRequest(), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PaginationResponse<PostServiceResponse> page => TypedResults.Ok(page.Select(PostApiResponse.From)),
        };
    }

    private static async Task<IResult> ListByBlogAsync(Guid blogId, IPostListByBlog service, CancellationToken ct)
    {
        return await service.ExecuteAsync(blogId, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PostServiceResponse[] items => TypedResults.Ok(items.Select(PostApiResponse.From)),
        };
    }

    private static async Task<IResult> CreateAsync(PostCreateApiRequest request, IPostCreate service, CancellationToken ct)
    {
        return await service.ExecuteAsync(new IPostCreate.Request(request.BlogId, request.Title), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PostServiceResponse post => TypedResults.Created((string?)null, PostApiResponse.From(post)),
        };
    }

    private static async Task<IResult> PublishAsync(Guid id, IPostPublish service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PostServiceResponse post => TypedResults.Ok(PostApiResponse.From(post)),
        };
    }
}
