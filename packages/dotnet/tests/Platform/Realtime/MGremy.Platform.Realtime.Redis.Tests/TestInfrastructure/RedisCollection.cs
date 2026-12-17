namespace MGremy.Platform.Realtime.Redis.Tests.TestInfrastructure;

/// <summary>Integration classes share one Redis container and run one after the other.</summary>
[CollectionDefinition(Name)]
public sealed class RedisCollection
{
    public const string Name = "Redis";
}
