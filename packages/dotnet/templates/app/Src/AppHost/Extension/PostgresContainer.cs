namespace AppHost.Extension;

public static class PostgresContainer
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<PostgresDatabaseResource> AddPostgresContainer(
            IResourceBuilder<ParameterResource> password)
        {
            return builder
                .AddPostgres("postgres", password: password, port: AppHostConstant.Port.Postgres)
                .WithDataVolume()
                .AddDatabase("database", AppHostConstant.DatabaseName);
        }
    }
}
