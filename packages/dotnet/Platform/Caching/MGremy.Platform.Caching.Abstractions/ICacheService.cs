namespace MGremy.Platform.Caching.Abstractions;

/// <summary>
///     The cache of a module, declared with <c>AddCache</c> and injected with the id of the module as key. Its keys and
///     tags cannot collide with the ones of another module. Where the entries live, and how a change reaches the other
///     instances, depends on the engine the host chooses with <c>AddCaching</c>.
/// </summary>
/// <remarks>
///     A given key always stores the same type, and never an EF Core entity: cache a dedicated model built with a
///     projection.
/// </remarks>
public interface ICacheService
{
    /// <summary>
    ///     Reads <paramref name="key" /> without creating it.
    /// </summary>
    /// <typeparam name="T">The type stored under the key.</typeparam>
    /// <param name="key">The key, unique within the module.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The cached value, or <see cref="CacheResult{T}.Miss" /> when the key is absent.</returns>
    ValueTask<CacheResult<T>> TryGetAsync<T>(string key, CancellationToken ct = default);

    /// <summary>
    ///     Reads <paramref name="key" />, or runs <paramref name="factory" /> and stores its result when absent.
    ///     Concurrent calls for the same key on one instance run the factory once.
    /// </summary>
    /// <remarks>
    ///     A <c>null</c> result is cached too: the code that creates the data must overwrite the key with
    ///     <see cref="SetAsync{T}" />, or remove it.
    /// </remarks>
    /// <typeparam name="T">The type stored under the key.</typeparam>
    /// <param name="key">The key, unique within the module.</param>
    /// <param name="factory">Creates the value when the key is absent.</param>
    /// <param name="tags">The tags of the entry, to remove it with <see cref="RemoveByTagAsync" />.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The cached or created value.</returns>
    ValueTask<T> GetOrSetAsync<T>(string key,
      Func<CancellationToken, ValueTask<T>> factory,
      IReadOnlyCollection<string>? tags = null,
      CancellationToken ct = default);

    /// <summary>
    ///     Stores <paramref name="value" /> under <paramref name="key" />, replacing the previous entry.
    /// </summary>
    /// <typeparam name="T">The type stored under the key.</typeparam>
    /// <param name="key">The key, unique within the module.</param>
    /// <param name="value">The value to store.</param>
    /// <param name="tags">The tags of the entry, to remove it with <see cref="RemoveByTagAsync" />.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the entry is stored.</returns>
    ValueTask SetAsync<T>(string key, T value,
      IReadOnlyCollection<string>? tags = null,
      CancellationToken ct = default);

    /// <summary>
    ///     Removes <paramref name="key" />; does nothing when it is absent.
    /// </summary>
    /// <param name="key">The key, unique within the module.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the entry is removed.</returns>
    ValueTask RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>
    ///     Removes every entry of the module tagged <paramref name="tag" />.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the entries are removed.</returns>
    ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default);

    /// <summary>
    ///     Removes every entry of the module; the caches of the other modules are left alone.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the entries are removed.</returns>
    ValueTask Clear(CancellationToken ct = default);
}
