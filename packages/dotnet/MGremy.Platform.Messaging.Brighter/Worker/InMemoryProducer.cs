using System.Diagnostics;
using MGremy.Platform.Messaging;
using Paramore.Brighter;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Puts a copy of a message in the queue of each handler, as a RabbitMQ exchange does: the in-memory bus of Brighter
///     has one queue for each message, which its subscribers would share.
/// </summary>
internal sealed class InMemoryProducer : IAmAMessageProducerAsync
{
    private readonly InternalBus _bus;
    private readonly ILookup<string, string> _queues;

    public Publication Publication { get; }

    public Activity? Span { get; set; }

    public IAmAMessageScheduler? Scheduler { get; set; }

    public InMemoryProducer(string exchange, InternalBus bus, IEnumerable<MessageHandlerRegistration> handlers)
    {
        Publication = new Publication { Topic = new RoutingKey(exchange) };
        _bus = bus;
        _queues = handlers.ToLookup(x => x.MessageName, x => x.QueueName);
    }

    public Task SendAsync(Message message, CancellationToken cancellationToken = default)
    {
        foreach (var queue in _queues[message.Header.Topic.Value])
        {
            var header = message.Header.Copy();
            header.Topic = new RoutingKey(queue);
            _bus.Enqueue(new Message(header, message.Body));
        }

        return Task.CompletedTask;
    }

    public Task SendWithDelayAsync(Message message, TimeSpan? delay, CancellationToken cancellationToken = default)
    {
        return SendAsync(message, cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
