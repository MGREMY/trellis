using Aspire.Hosting.Dotnet;

namespace AppHost.Extension;

public static class ApiProject
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<DotnetProjectResource> AddApi(
            IResourceBuilder<PostgresDatabaseResource> postgres,
            IResourceBuilder<RedisResource> redis)
        {
            return builder
                .AddDotnetProject("api", "../Host/MyApp.Host.Api/MyApp.Host.Api.csproj")
                .WithEnvironment("Api__Database__ConnectionString", postgres)
                .WithEnvironment("Api__Cache__ConnectionString", redis)
                .WithEnvironment("Api__Auth__Authority", AppHostConstant.Auth.Authority)
                .WithEnvironment("Api__Auth__Audience", AppHostConstant.Auth.Audience)
                .WithHttpHealthCheck("/health");
        }
    }
}
