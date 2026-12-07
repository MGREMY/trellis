namespace MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;

/// <summary>Integration classes share the containers and run one after the other, each test in its own database and virtual host.</summary>
[CollectionDefinition(Name)]
public sealed class MessagingCollection
{
    public const string Name = "Messaging";
}
