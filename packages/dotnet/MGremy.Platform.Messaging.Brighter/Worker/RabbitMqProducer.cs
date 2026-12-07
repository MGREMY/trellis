using System.Diagnostics;
using Paramore.Brighter;
using Paramore.Brighter.MessagingGateway.RMQ.Async;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     The RabbitMQ producer of Brighter without its confirmation events, so that Brighter marks a message as sent during
///     the sweep, under its lock. Sending already waits for the broker to confirm.
/// </summary>
/// <remarks>
///     With the events, the message is marked in the background: another Worker can take the lock before that and send it
///     again. Brighter also only listens to the producers that exist at startup, not to those created on first use.
/// </remarks>
internal sealed class RabbitMqProducer : IAmAMessageProducerAsync, IDisposable
{
    private readonly RmqMessageProducer _producer;

    public Publication Publication => _producer.Publication;

    public Activity? Span
    {
        get => _producer.Span;
        set => _producer.Span = value;
    }

    public IAmAMessageScheduler? Scheduler { get; set; }

    public RabbitMqProducer(RmqMessageProducer producer)
    {
        _producer = producer;
    }

    public Task SendAsync(Message message, CancellationToken cancellationToken = default)
    {
        return _producer.SendAsync(message, cancellationToken);
    }

    public Task SendWithDelayAsync(Message message, TimeSpan? delay, CancellationToken cancellationToken = default)
    {
        return _producer.SendWithDelayAsync(message, delay, cancellationToken);
    }

    public void Dispose()
    {
        _producer.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _producer.DisposeAsync();
    }
}
