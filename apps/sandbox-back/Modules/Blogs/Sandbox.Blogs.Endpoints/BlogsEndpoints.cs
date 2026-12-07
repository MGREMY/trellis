using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Contracts;
using Sandbox.Common;
using Sandbox.Common.Http;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Blogs.Endpoints;

public static class BlogsEndpoints
{
    extension(ModuleEndpointRouteBuilder endpoints)
    {
        public void MapBlogsEndpoints()
        {
            var api = endpoints.MapGroup(string.Empty).HasApiVersion(1.0);

            api.MapMethods(string.Empty, ["QUERY"], ListAsync)
                .RequirePermission(BlogsPermissions.Read)
                .Produces<PaginationResponse<BlogApiResponse>>();
            api.MapPost(string.Empty, CreateAsync)
                .RequirePermission(BlogsPermissions.Write)
                .Produces<BlogApiResponse>(StatusCodes.Status201Created);
            api.MapGet("/{id:guid}", GetAsync).RequirePermission(BlogsPermissions.Read).Produces<BlogApiResponse>();
            api.MapPut("/{id:guid}", UpdateAsync).RequirePermission(BlogsPermissions.Write).Produces<BlogApiResponse>();

            // Only with the posts: the service behind it does not exist otherwise
            if (endpoints.IsActive(PostsModule.Id))
                api.MapGet("/{id:guid}/posts", ListPostsAsync)
                    .RequirePermission(BlogsPermissions.Read)
                    .RequirePermission(PostsPermissions.Read)
                    .Produces<BlogPostApiResponse[]>();
        }
    }

    private static async Task<IResult> ListAsync(PaginationApiRequest request, IBlogList service, CancellationToken ct)
    {
        return await service.ExecuteAsync(request.ToServiceRequest(), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PaginationResponse<BlogServiceResponse> page => TypedResults.Ok(page.Select(BlogApiResponse.From)),
        };
    }

    private static async Task<IResult> CreateAsync(BlogApiRequest request, IBlogCreate service, CancellationToken ct)
    {
        return await service.ExecuteAsync(new IBlogCreate.Request(request.Name, request.Description), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            BlogServiceResponse blog => TypedResults.Created($"/blogs/{blog.Id}", BlogApiResponse.From(blog)),
        };
    }

    private static async Task<IResult> GetAsync(Guid id, IBlogGetById service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            BlogServiceResponse blog => TypedResults.Ok(BlogApiResponse.From(blog)),
        };
    }

    private static async Task<IResult> UpdateAsync(Guid id, BlogApiRequest request, IBlogUpdate service, CancellationToken ct)
    {
        return await service.ExecuteAsync(new IBlogUpdate.Request(id, request.Name, request.Description), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            BlogServiceResponse blog => TypedResults.Ok(BlogApiResponse.From(blog)),
        };
    }

    private static async Task<IResult> ListPostsAsync(Guid id, IPostListByBlog service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PostServiceResponse[] items => TypedResults.Ok(items.Select(BlogPostApiResponse.From)),
        };
    }
}
