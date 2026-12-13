namespace MGremy.Platform.Caching.Abstractions;

/// <summary>
///     Creates the cache of a module. A cache engine, such as FusionCache, implements it; the modules never use it.
/// </summary>
public interface ICacheEngine
{
    /// <summary>
    ///     Creates the cache of a module. It is called once per module, and the cache lives as long as the host.
    /// </summary>
    /// <param name="moduleId">The identifier of the module: its keys and tags cannot collide with the ones of another module.</param>
    /// <returns>The cache of the module.</returns>
    ICacheService Create(string moduleId);
}
