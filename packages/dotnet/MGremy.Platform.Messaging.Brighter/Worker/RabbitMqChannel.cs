using Paramore.Brighter;
using Paramore.Brighter.MessagingGateway.RMQ.Async;
using Paramore.Brighter.Observability;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>The RabbitMQ channels of Brighter, which survive an acknowledgement that fails.</summary>
/// <remarks>
///     In Brighter 10.8.2, an acknowledgement that fails because the broker is down ends the message pump, and nothing
///     starts it again. Ignoring the failure is safe: the broker never received the answer, so it delivers the message
///     again, and the inbox knows whether it was handled. Brighter already logs the failure.
/// </remarks>
internal sealed class RabbitMqChannelFactory(ChannelFactory inner) : IAmAChannelFactory
{
    public IAmAChannelSync CreateSyncChannel(Subscription subscription)
    {
        throw new NotSupportedException("The message pumps are asynchronous.");
    }

    public IAmAChannelAsync CreateAsyncChannel(Subscription subscription)
    {
        return new RabbitMqChannel(inner.CreateAsyncChannel(subscription));
    }

    public async Task<IAmAChannelAsync> CreateAsyncChannelAsync(Subscription subscription, CancellationToken ct = default)
    {
        return new RabbitMqChannel(await inner.CreateAsyncChannelAsync(subscription, ct));
    }

    private sealed class RabbitMqChannel(IAmAChannelAsync inner) : IAmAChannelAsync, IHaveAMessagingSystem
    {
        public MessagingSystem MessagingSystem => MessagingSystem.RabbitMQ;

        public ChannelName Name => inner.Name;

        public RoutingKey RoutingKey => inner.RoutingKey;

        public Task AcknowledgeAsync(Message message, CancellationToken cancellationToken = default)
        {
            return IgnoreFailureAsync(inner.AcknowledgeAsync(message, cancellationToken));
        }

        public Task NackAsync(Message message, CancellationToken cancellationToken = default)
        {
            return IgnoreFailureAsync(inner.NackAsync(message, cancellationToken));
        }

        public Task<bool> RejectAsync(Message message, MessageRejectionReason? reason = null, CancellationToken cancellationToken = default)
        {
            return IgnoreFailureAsync(inner.RejectAsync(message, reason, cancellationToken));
        }

        public Task<bool> RequeueAsync(Message message, TimeSpan? timeOut = null, CancellationToken cancellationToken = default)
        {
            return inner.RequeueAsync(message, timeOut, cancellationToken);
        }

        public Task<Message> ReceiveAsync(TimeSpan? timeout, CancellationToken cancellationToken = default)
        {
            return inner.ReceiveAsync(timeout, cancellationToken);
        }

        public Task PurgeAsync(CancellationToken cancellationToken = default) => inner.PurgeAsync(cancellationToken);

        public void Enqueue(params Message[] message) => inner.Enqueue(message);

        public void Stop(RoutingKey topic) => inner.Stop(topic);

        public void Dispose() => inner.Dispose();

        public ValueTask DisposeAsync() => inner.DisposeAsync();

        private static async Task<bool> IgnoreFailureAsync(Task answer)
        {
            try
            {
                await answer;

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
