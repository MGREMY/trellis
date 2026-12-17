using Aspire.Hosting.Dotnet;

namespace AppHost.Extension;

public static class GatewayProject
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<DotnetProjectResource> AddGateway(
            IResourceBuilder<DotnetProjectResource> api,
            IResourceBuilder<RedisResource> redis,
            IResourceBuilder<ParameterResource> clientSecret)
        {
            var gateway = builder.AddDotnetProject("gateway", "../Host/MyApp.Host.Gateway/MyApp.Host.Gateway.csproj");

            return gateway
                .WithUrls(context =>
                {
                    var http = gateway.GetEndpoint("http").Url;

                    context.Urls.Clear();
                    context.Urls.Add(new ResourceUrlAnnotation { Url = $"{http}/api/scalar", DisplayText = "Scalar" });
                    context.Urls.Add(new ResourceUrlAnnotation { Url = $"{http}/app", DisplayText = "Application" });
                })
                .WithEnvironment("Gateway__Cache__ConnectionString", redis)
                .WithEnvironment("Gateway__Auth__Authority", AppHostConstant.Auth.Authority)
                .WithEnvironment("Gateway__Auth__ClientId", AppHostConstant.Auth.GatewayClientId)
                .WithEnvironment("Gateway__Auth__ClientSecret", clientSecret)
                .WithEnvironment("Gateway__Auth__Audience", AppHostConstant.Auth.Audience)
                .WithEnvironment("Gateway__Clusters__back", api.GetEndpoint("http"))
                // The front is not started here: run it on its own
                .WithEnvironment("Gateway__Clusters__front", AppHostConstant.FrontAddress)
                .WithHttpHealthCheck("/health");
        }
    }
}
