namespace MGremy.Platform.Caching.FusionCache.Redis.Tests.TestInfrastructure;

/// <summary>Integration classes share one Redis container and run one after the other: each test starts from an empty Redis.</summary>
[CollectionDefinition(Name)]
public sealed class RedisCollection
{
    public const string Name = "Redis";
}
