using MGremy.Platform.Modules;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Blogs.Abstractions;
using Sandbox.Domain.Blogs;

namespace Sandbox.Blogs.Services;

public static class BlogsServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddBlogsServices()
        {
            return services
                .AddModuleOwnership<Blog>()
                .AddScoped<IBlogList, BlogList>()
                .AddScoped<IBlogGetById, BlogGetById>()
                .AddScoped<IBlogCreate, BlogCreate>()
                .AddScoped<IBlogUpdate, BlogUpdate>();
        }
    }
}
