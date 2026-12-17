using System.Collections.Concurrent;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Transport;
using MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests;

public sealed partial class RabbitMqTransportTests
{
    /// <summary>The transport alone on a virtual host of its own: the queue of beta for the messages of alpha.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(RabbitMqFixture rabbitMq) : IAsyncLifetime
    {
        private const string Module = "alpha";
        private const string Name = "alpha.alpha-message";
        private const string Queue = "beta.on.alpha.alpha-message";
        private const string ErrorQueue = Queue + ".errors";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly ConcurrentQueue<IncomingMessage> _received = new();
        private readonly List<IAsyncDisposable> _subscriptions = [];
        private Broker _broker = null!;
        private TransportServices _services = null!;

        public async ValueTask InitializeAsync()
        {
            _broker = await Broker.CreateAsync(rabbitMq, Ct);
            _services = new TransportServices(_broker.ConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var subscription in _subscriptions)
                await subscription.DisposeAsync();

            await _services.DisposeAsync();
            await _broker.DisposeAsync();
        }

        [Fact]
        public async Task SendAsync_SubscribedQueue_DeliversTheMessageWithAllItsFields()
        {
            await SubscribeAsync(Record);
            var traceParent = $"00-{Guid.NewGuid():N}-{Guid.NewGuid().ToString("N")[..16]}-01";
            var message = TransportServices.Message(Module, Name, initiatedBy: "system:alpha.cleanup", traceParent: traceParent);

            await _services.Transport.SendAsync(message, Ct);

            await Eventually.ShouldBeTrueAsync(() => !_received.IsEmpty, Ct);
            _received.ShouldHaveSingleItem().ShouldBe(new IncomingMessage(
                message.Id, Name, message.Body, "system:alpha.cleanup", traceParent));
        }

        [Fact]
        public async Task SendAsync_NoTrace_DeliversNone()
        {
            await SubscribeAsync(Record);

            await _services.Transport.SendAsync(TransportServices.Message(Module, Name), Ct);

            await Eventually.ShouldBeTrueAsync(() => !_received.IsEmpty, Ct);
            _received.ShouldHaveSingleItem().TraceParent.ShouldBeNull();
        }

        [Fact]
        public async Task SendAsync_MessageNobodyHandles_IsAcceptedAndDeclaresTheExchangeOfItsModule()
        {
            await _services.Transport.SendAsync(TransportServices.Message("gamma", "gamma.gamma-message"), Ct);

            (await _broker.ExchangeExistsAsync("gamma", Ct)).ShouldBeTrue();
        }

        [Fact]
        public async Task SendAsync_ChannelClosedByTheBroker_SendsTheNextMessages()
        {
            await _services.Transport.SendAsync(TransportServices.Message("gamma", "gamma.gamma-message"), Ct);
            // Publishing to a missing exchange makes the broker close the channel
            await _broker.DeleteExchangeAsync("gamma", Ct);
            await Should.ThrowAsync<Exception>(() =>
                _services.Transport.SendAsync(TransportServices.Message("gamma", "gamma.gamma-message"), Ct));

            await _services.Transport.SendAsync(TransportServices.Message("gamma", "gamma.gamma-message"), Ct);

            (await _broker.ExchangeExistsAsync("gamma", Ct)).ShouldBeTrue();
        }

        [Fact]
        public async Task SendAsync_OtherMessageOfTheModule_DoesNotReachTheQueue()
        {
            await SubscribeAsync(Record);

            await _services.Transport.SendAsync(TransportServices.Message(Module, "alpha.other-message"), Ct);
            await _services.Transport.SendAsync(TransportServices.Message(Module, Name), Ct);

            await Eventually.ShouldBeTrueAsync(() => !_received.IsEmpty, Ct);
            await Task.Delay(500, Ct);
            _received.ShouldHaveSingleItem().Name.ShouldBe(Name);
        }

        [Fact]
        public async Task SubscribeAsync_HandlingFails_MovesTheMessageToItsErrorQueueAndGoesOn()
        {
            var failing = TransportServices.Message(Module, Name, body: "fail");
            await SubscribeAsync((message, _) =>
            {
                if (message.Body == "fail")
                    throw new InvalidOperationException("The handler failed.");

                return Record(message, default);
            });

            await _services.Transport.SendAsync(failing, Ct);
            await _services.Transport.SendAsync(TransportServices.Message(Module, Name), Ct);

            await Eventually.ShouldBeTrueAsync(async () => await _broker.CountAsync(ErrorQueue, Ct) == 1, Ct);
            await Eventually.ShouldBeTrueAsync(() => !_received.IsEmpty, Ct);
            (await _broker.GetAsync(ErrorQueue, Ct))!.BasicProperties.MessageId.ShouldBe(failing.Id.ToString());
            (await _broker.CountAsync(Queue, Ct)).ShouldBe(0u);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("not-a-guid")]
        public async Task SubscribeAsync_MessageWithoutValidId_GoesToTheErrorQueueWithoutBeingHandled(string? messageId)
        {
            await SubscribeAsync(Record);

            await _broker.PublishAsync(Module, Name, messageId, """{"title":"Hello"}""", Ct);

            await Eventually.ShouldBeTrueAsync(async () => await _broker.CountAsync(ErrorQueue, Ct) == 1, Ct);
            _received.ShouldBeEmpty();
        }

        [Fact]
        public async Task SubscribeAsync_StoppedWhileHandling_LeavesTheMessageToBeDeliveredAgain()
        {
            using var stopping = new CancellationTokenSource();
            var started = new TaskCompletionSource();
            var first = await _services.Transport.SubscribeAsync(
                Subscription(),
                async (_, ct) =>
                {
                    started.TrySetResult();
                    await Task.Delay(Timeout.Infinite, ct);
                },
                stopping.Token);
            var message = TransportServices.Message(Module, Name);
            await _services.Transport.SendAsync(message, Ct);
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);

            await stopping.CancelAsync();
            await first.DisposeAsync();
            await SubscribeAsync(Record);

            await Eventually.ShouldBeTrueAsync(() => !_received.IsEmpty, Ct);
            _received.ShouldHaveSingleItem().Id.ShouldBe(message.Id);
            (await _broker.CountAsync(ErrorQueue, Ct)).ShouldBe(0u);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public async Task SubscribeAsync_Parallelism_HandlesThatManyMessagesAtOnce(int parallelism)
        {
            var running = 0;
            var maximum = 0;
            var release = new TaskCompletionSource();
            await SubscribeAsync(
                async (_, _) =>
                {
                    var now = Interlocked.Increment(ref running);
                    InterlockedMax(ref maximum, now);
                    await release.Task;
                    Interlocked.Decrement(ref running);
                },
                parallelism);

            for (var i = 0; i < 4; i++)
                await _services.Transport.SendAsync(TransportServices.Message(Module, Name), Ct);

            await Eventually.ShouldBeTrueAsync(() => Volatile.Read(ref maximum) == parallelism, Ct);
            // Long enough for a message beyond the parallelism to start, if one could
            await Task.Delay(500, Ct);
            Volatile.Read(ref maximum).ShouldBe(parallelism);
            release.SetResult();
        }

        private static QueueSubscription Subscription(int parallelism = 1)
        {
            return new QueueSubscription(Queue, Module, Name, parallelism);
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int current;
            while ((current = Volatile.Read(ref target)) < value
                   && Interlocked.CompareExchange(ref target, value, current) != current)
            {
            }
        }

        private Task Record(IncomingMessage message, CancellationToken ct)
        {
            _received.Enqueue(message);

            return Task.CompletedTask;
        }

        private async Task SubscribeAsync(Func<IncomingMessage, CancellationToken, Task> onMessage, int parallelism = 1)
        {
            _subscriptions.Add(await _services.Transport.SubscribeAsync(Subscription(parallelism), onMessage, Ct));
        }
    }
}
