using MGremy.Platform.Realtime.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace MGremy.Platform.Realtime.Redis;

/// <summary>
///     <see cref="IRealtimeSignal" /> on Redis publish/subscribe. Connects when first used, and again on the next use when
///     the first connection failed.
/// </summary>
internal sealed partial class RedisRealtimeSignal : IRealtimeSignal, IAsyncDisposable
{
    [LoggerMessage(Level = LogLevel.Error,
        Message = "A callback of the realtime channel {Channel} failed; the subscription continues")]
    private partial void LogCallbackFailed(Exception exception, string channel);

    private sealed class Subscription : IAsyncDisposable
    {
        private readonly ChannelMessageQueue _queue;

        public Subscription(ChannelMessageQueue queue)
        {
            _queue = queue;
        }

        public async ValueTask DisposeAsync()
        {
            await _queue.UnsubscribeAsync();
        }
    }

    private readonly string _connectionString;
    private readonly ILogger<RedisRealtimeSignal> _logger;
    private readonly SemaphoreSlim _connecting = new(1, 1);
    private IConnectionMultiplexer? _connection;

    public RedisRealtimeSignal(IOptions<RedisRealtimeOption> option, ILogger<RedisRealtimeSignal> logger)
    {
        _connectionString = option.Value.ConnectionString;
        _logger = logger;
    }

    public async Task PublishAsync(string channel, string payload, CancellationToken ct = default)
    {
        var subscriber = await GetSubscriberAsync(ct);

        await subscriber.PublishAsync(RedisChannel.Literal(channel), payload);
    }

    public async Task<IAsyncDisposable> SubscribeAsync(
        string channel,
        Func<string, Task> callback,
        CancellationToken ct = default)
    {
        var subscriber = await GetSubscriberAsync(ct);

        // One queue by subscription: its messages are handled one after the other, and unsubscribing it leaves the other
        // callbacks of the channel subscribed
        var queue = await subscriber.SubscribeAsync(RedisChannel.Literal(channel));
        queue.OnMessage(message => InvokeAsync(channel, callback, message.Message.ToString()));

        return new Subscription(queue);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();

        _connecting.Dispose();
    }

    private async Task<ISubscriber> GetSubscriberAsync(CancellationToken ct)
    {
        if (_connection is { } connected)
            return connected.GetSubscriber();

        await _connecting.WaitAsync(ct);
        try
        {
            // A failed attempt is not kept: the next call tries again
            _connection ??= await ConnectionMultiplexer.ConnectAsync(_connectionString);

            return _connection.GetSubscriber();
        }
        finally
        {
            _connecting.Release();
        }
    }

    private async Task InvokeAsync(string channel, Func<string, Task> callback, string payload)
    {
        try
        {
            await callback(payload);
        }
        catch (Exception exception)
        {
            // The subscription goes on: one failing payload must not silence the channel
            LogCallbackFailed(exception, channel);
        }
    }
}
