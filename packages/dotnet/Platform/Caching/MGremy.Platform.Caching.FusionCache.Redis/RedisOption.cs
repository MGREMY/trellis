namespace MGremy.Platform.Caching.FusionCache.Redis;

/// <summary>
///     The Redis of the cache.
/// </summary>
public sealed class RedisOption
{
    /// <summary>Gets or sets the connection string of Redis, such as <c>localhost:6379</c>.</summary>
    public string ConnectionString { get; set; } = "";
}
