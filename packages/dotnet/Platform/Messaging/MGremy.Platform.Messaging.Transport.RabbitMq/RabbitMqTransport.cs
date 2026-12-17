using System.Text;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Transport;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MGremy.Platform.Messaging.Transport.RabbitMq;

internal sealed class RabbitMqTransport : IMessageTransport, IAsyncDisposable
{
    private sealed class Subscription : IAsyncDisposable
    {
        private readonly IChannel _channel;
        private readonly string _consumerTag;

        public Subscription(IChannel channel, string consumerTag)
        {
            _channel = channel;
            _consumerTag = consumerTag;
        }

        public async ValueTask DisposeAsync()
        {
            await _channel.BasicCancelAsync(_consumerTag, noWait: false, CancellationToken.None);
            await _channel.CloseAsync(CancellationToken.None);
            await _channel.DisposeAsync();
        }
    }

    private readonly RabbitMqConnection _connection;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly HashSet<string> _declaredExchanges = [];
    private IChannel? _sendChannel;

    public RabbitMqTransport(RabbitMqConnection connection)
    {
        _connection = connection;
    }

    public async Task SendAsync(OutgoingMessage message, CancellationToken ct)
    {
        var properties = new BasicProperties
        {
            MessageId = message.Id.ToString(),
            Type = message.Name,
            ContentType = RabbitMqConstants.ContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Timestamp = new AmqpTimestamp(message.CreatedAt.ToUnixTimeSeconds()),
            Headers = new Dictionary<string, object?>
            {
                [RabbitMqConstants.InitiatedByHeader] = message.InitiatedBy,
                [RabbitMqConstants.TraceParentHeader] = message.TraceParent,
            },
        };

        // One channel shared by the sends, one send at a time: a channel must not publish from two threads at once
        await _sendLock.WaitAsync(ct);
        try
        {
            var channel = await GetSendChannelAsync(ct);

            // Publishing to an exchange that does not exist closes the channel: it is declared once per channel
            if (!_declaredExchanges.Contains(message.ModuleId))
            {
                await DeclareModuleExchangeAsync(channel, message.ModuleId, ct);
                _declaredExchanges.Add(message.ModuleId);
            }

            // Returns once the broker has written the message: with the confirmations, a lost message throws here and
            // stays in the outbox
            await channel.BasicPublishAsync(
                message.ModuleId,
                message.Name,
                mandatory: false,
                properties,
                Encoding.UTF8.GetBytes(message.Body),
                ct);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async Task<IAsyncDisposable> SubscribeAsync(
        QueueSubscription subscription,
        Func<IncomingMessage, CancellationToken, Task> onMessage,
        CancellationToken ct)
    {
        var connection = await _connection.GetAsync(ct);
        var parallelism = (ushort)subscription.Parallelism;

        // A channel per queue, handling up to Parallelism messages at once, and receiving no more than that in advance
        var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: false,
                publisherConfirmationTrackingEnabled: false,
                consumerDispatchConcurrency: parallelism),
            ct);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: parallelism, global: false, ct);

        await DeclareQueueAsync(channel, subscription, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            // Read now: the body is released once this handler returns
            var message = ToIncomingMessage(delivery);

            try
            {
                if (message is null)
                    throw new FormatException(
                        $"The message has no valid identifier: '{delivery.BasicProperties.MessageId}'.");

                await onMessage(message, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Stopping: the message is left unanswered, and delivered again once the channel is closed
                return;
            }
            catch
            {
                // The error queue keeps it: it is not delivered again
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, CancellationToken.None);
                return;
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, CancellationToken.None);
        };

        var consumerTag = await channel.BasicConsumeAsync(subscription.Queue, autoAck: false, consumer, ct);

        return new Subscription(channel, consumerTag);
    }

    public async ValueTask DisposeAsync()
    {
        if (_sendChannel is not null)
            await _sendChannel.DisposeAsync();

        _sendLock.Dispose();
    }

    private static async Task DeclareModuleExchangeAsync(IChannel channel, string moduleId, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(moduleId, ExchangeType.Direct, durable: true, autoDelete: false,
            cancellationToken: ct);
    }

    private static async Task DeclareQueueAsync(IChannel channel, QueueSubscription subscription, CancellationToken ct)
    {
        var errorQueue = subscription.Queue + RabbitMqConstants.ErrorQueueSuffix;

        await channel.ExchangeDeclareAsync(
            RabbitMqConstants.ErrorExchange,
            ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: ct);
        await channel.QueueDeclareAsync(errorQueue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);
        await channel.QueueBindAsync(errorQueue, RabbitMqConstants.ErrorExchange, errorQueue, cancellationToken: ct);

        await DeclareModuleExchangeAsync(channel, subscription.ModuleId, ct);
        await channel.QueueDeclareAsync(
            subscription.Queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = RabbitMqConstants.ErrorExchange,
                ["x-dead-letter-routing-key"] = errorQueue,
            },
            cancellationToken: ct);
        await channel.QueueBindAsync(subscription.Queue, subscription.ModuleId, subscription.MessageName,
            cancellationToken: ct);
    }

    private static IncomingMessage? ToIncomingMessage(BasicDeliverEventArgs delivery)
    {
        var properties = delivery.BasicProperties;

        if (!Guid.TryParse(properties.MessageId, out var id))
            return null;

        return new IncomingMessage(
            id,
            properties.Type ?? delivery.RoutingKey,
            Encoding.UTF8.GetString(delivery.Body.Span),
            ReadHeader(properties, RabbitMqConstants.InitiatedByHeader),
            ReadHeader(properties, RabbitMqConstants.TraceParentHeader));
    }

    private static string? ReadHeader(IReadOnlyBasicProperties properties, string name)
    {
        // The client gives the string headers back as bytes
        return properties.Headers?.TryGetValue(name, out var value) is true && value is byte[] bytes
            ? Encoding.UTF8.GetString(bytes)
            : null;
    }

    private async Task<IChannel> GetSendChannelAsync(CancellationToken ct)
    {
        if (_sendChannel is { IsOpen: true }) return _sendChannel;

        // The client reopens a lost connection, never a channel closed by the broker. The exchanges are declared again:
        // a missing one may be what closed it
        if (_sendChannel is not null)
        {
            await _sendChannel.DisposeAsync();
            _sendChannel = null;
            _declaredExchanges.Clear();
        }

        var connection = await _connection.GetAsync(ct);

        return _sendChannel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);
    }
}
