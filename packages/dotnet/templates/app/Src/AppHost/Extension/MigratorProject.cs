using Aspire.Hosting.Dotnet;

namespace AppHost.Extension;

public static class MigratorProject
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<DotnetProjectResource> AddMigrator(IResourceBuilder<PostgresDatabaseResource> postgres)
        {
            return builder
                .AddDotnetProject("migrator", "../Host/MyApp.Host.Migrator/MyApp.Host.Migrator.csproj")
                .WithEnvironment("Migrator__Database__ConnectionString", postgres);
        }
    }
}
