using MGremy.Platform.Messaging.Abstractions.Consumers;
using MGremy.Platform.Messaging.Abstractions.Transport;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Messaging.Receiving;

/// <summary>
///     Listens to the queue of every handler of the active modules, and gives its messages to the
///     <see cref="MessageProcessor" />. The queues are created when the Worker starts.
/// </summary>
internal sealed class MessageReceiver : IHostedService
{
    private readonly IEnumerable<MessageHandlerRegistration> _handlers;
    private readonly IMessageTransport _transport;
    private readonly MessageProcessor _processor;
    private readonly CancellationTokenSource _stopping = new();
    private readonly List<IAsyncDisposable> _subscriptions = [];

    public MessageReceiver(
        IEnumerable<MessageHandlerRegistration> handlers,
        IMessageTransport transport,
        MessageProcessor processor)
    {
        _handlers = handlers;
        _transport = transport;
        _processor = processor;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var handler in _handlers)
        {
            var subscription = new QueueSubscription(
                handler.QueueName,
                handler.PublisherId,
                handler.MessageName,
                handler.Parallelism);

            // Cancelled when the host stops, not when the start ends: the messages are handled until then
            _subscriptions.Add(await _transport.SubscribeAsync(
                subscription,
                (message, ct) => _processor.ProcessAsync(handler, message, ct),
                _stopping.Token));
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        // The messages being handled stop, unanswered: the broker delivers them again
        await _stopping.CancelAsync();

        foreach (var subscription in _subscriptions)
            await subscription.DisposeAsync();

        _stopping.Dispose();
    }
}
