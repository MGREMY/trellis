namespace AppHost.Extension;

public static class RabbitMqContainer
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<RabbitMQServerResource> AddRabbitMqContainer(
            IResourceBuilder<ParameterResource> password)
        {
            return builder.AddRabbitMQ("rabbitmq", password: password, port: AppHostConstant.Port.RabbitMq);
        }
    }
}
