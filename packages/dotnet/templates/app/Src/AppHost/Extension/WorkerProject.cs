using Aspire.Hosting.Dotnet;

namespace AppHost.Extension;

public static class WorkerProject
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<DotnetProjectResource> AddWorker(
            IResourceBuilder<PostgresDatabaseResource> postgres,
            IResourceBuilder<RedisResource> redis,
            IResourceBuilder<RabbitMQServerResource> rabbitMq)
        {
            return builder
                .AddDotnetProject("worker", "../Host/MyApp.Host.Worker/MyApp.Host.Worker.csproj")
                .WithEnvironment("Worker__Database__ConnectionString", postgres)
                .WithEnvironment("Worker__Cache__ConnectionString", redis)
                .WithEnvironment("Worker__MessageBroker__ConnectionString", rabbitMq);
        }
    }
}
