namespace MGremy.Platform.Realtime.Abstractions;

/// <summary>
///     Broadcasts short-lived signals to every running instance. A signal is not stored: an instance that is not
///     subscribed when it is published never receives it.
/// </summary>
public interface IRealtimeSignal
{
    /// <summary>Publishes a payload on a channel.</summary>
    /// <param name="channel">The channel name.</param>
    /// <param name="payload">The payload, as text.</param>
    /// <param name="ct">The cancellation token.</param>
    Task PublishAsync(string channel, string payload, CancellationToken ct = default);

    /// <summary>Listens to a channel.</summary>
    /// <param name="channel">The channel name.</param>
    /// <param name="callback">Called with each payload published on the channel.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>An object that stops the subscription when disposed.</returns>
    Task<IAsyncDisposable> SubscribeAsync(string channel, Func<string, Task> callback, CancellationToken ct = default);
}
