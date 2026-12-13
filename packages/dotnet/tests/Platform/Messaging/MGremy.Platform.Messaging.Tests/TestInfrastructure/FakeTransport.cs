using System.Collections.Concurrent;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Transport;

namespace MGremy.Platform.Messaging.Tests.TestInfrastructure;

/// <summary>A broker in memory: the tests deliver the messages of a queue themselves, and see what was sent.</summary>
public sealed class FakeTransport : IMessageTransport
{
    private readonly ConcurrentDictionary<string, Func<IncomingMessage, CancellationToken, Task>> _queues = new();

    public ConcurrentQueue<OutgoingMessage> Sent { get; } = new();

    public ConcurrentDictionary<string, QueueSubscription> Subscriptions { get; } = new();

    /// <summary>The send of the message with this id throws, as a broker refusing it would.</summary>
    public Guid? FailOn { get; set; }

    public Task SendAsync(OutgoingMessage message, CancellationToken ct)
    {
        if (message.Id == FailOn)
            throw new InvalidOperationException("The broker refused the message.");

        Sent.Enqueue(message);

        return Task.CompletedTask;
    }

    public Task<IAsyncDisposable> SubscribeAsync(
        QueueSubscription subscription,
        Func<IncomingMessage, CancellationToken, Task> onMessage,
        CancellationToken ct)
    {
        Subscriptions[subscription.Queue] = subscription;
        _queues[subscription.Queue] = onMessage;

        return Task.FromResult<IAsyncDisposable>(new Unsubscribe(() => _queues.TryRemove(subscription.Queue, out _)));
    }

    /// <summary>Delivers a message to a queue: throws when the message would go to the error queue.</summary>
    public Task DeliverAsync(string queue, IncomingMessage message, CancellationToken ct)
    {
        return _queues[queue](message, ct);
    }

    private sealed class Unsubscribe(Action unsubscribe) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            unsubscribe();

            return ValueTask.CompletedTask;
        }
    }
}
