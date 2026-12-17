namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;

/// <summary>Integration classes share the PostgreSQL and RabbitMQ containers and run one after the other.</summary>
[CollectionDefinition(Name)]
public sealed class MessagingCollection
{
    public const string Name = "Messaging";
}
