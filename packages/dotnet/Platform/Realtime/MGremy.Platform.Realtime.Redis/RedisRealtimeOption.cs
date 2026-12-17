namespace MGremy.Platform.Realtime.Redis;

/// <summary>
///     The Redis of the realtime signals.
/// </summary>
public sealed class RedisRealtimeOption
{
    /// <summary>Gets or sets the connection string of Redis, such as <c>localhost:6379</c>.</summary>
    public string ConnectionString { get; set; } = "";
}
