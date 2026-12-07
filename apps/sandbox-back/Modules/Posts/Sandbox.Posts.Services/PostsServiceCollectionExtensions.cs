using MGremy.Platform.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;

namespace Sandbox.Posts.Services;

public static class PostsServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPostsServices(IConfigurationSection configuration)
        {
            services
                .AddOptions<PostsOption>()
                .Bind(configuration)
                .Validate(x => x.DraftRetention > TimeSpan.Zero, $"{configuration.Path}:{nameof(PostsOption.DraftRetention)} must be positive.")
                .ValidateOnStart();

            return services
                .AddModuleOwnership<Post>()
                .AddScoped<IPostList, PostList>()
                .AddScoped<IPostListByBlog, PostListByBlog>()
                .AddScoped<IPostCountByBlogs, PostCountByBlogs>()
                .AddScoped<IPostCreate, PostCreate>()
                .AddScoped<IPostPublish, PostPublish>();
        }
    }
}
