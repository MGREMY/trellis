namespace MGremy.Platform.Caching.FusionCache;

/// <summary>
///     The settings of the FusionCache of every module.
/// </summary>
public sealed class FusionCacheOption
{
    /// <summary>Gets or sets how long an entry stays in the cache when its call gives no duration. 5 minutes by default.</summary>
    public TimeSpan Duration { get; set; } = FusionCacheConstants.DefaultDuration;
}
