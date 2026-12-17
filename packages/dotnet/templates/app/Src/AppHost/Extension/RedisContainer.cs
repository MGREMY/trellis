namespace AppHost.Extension;

public static class RedisContainer
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<RedisResource> AddRedisContainer(IResourceBuilder<ParameterResource> password)
        {
            var redis = builder.AddRedis("redis", AppHostConstant.Port.Redis, password);

            // No TLS between local processes: the development certificate is not always trusted
#pragma warning disable ASPIRECERTIFICATES001
            redis.WithoutHttpsCertificate();
#pragma warning restore ASPIRECERTIFICATES001

            return redis;
        }
    }
}
