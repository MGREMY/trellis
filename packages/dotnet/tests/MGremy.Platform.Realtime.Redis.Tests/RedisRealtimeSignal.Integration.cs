using MGremy.Platform.Realtime.Redis.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.Logging;

namespace MGremy.Platform.Realtime.Redis.Tests;

public sealed partial class RedisRealtimeSignalTests
{
    /// <summary>Two instances, each with a connection of its own, on the same Redis.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(RedisCollection.Name)]
    public sealed class Integration(RedisFixture redis) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly List<SignalHost> _hosts = [];
        private readonly List<IAsyncDisposable> _subscriptions = [];

        public async ValueTask InitializeAsync()
        {
            await redis.FlushAsync(Ct);
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var subscription in _subscriptions)
                await subscription.DisposeAsync();

            foreach (var host in _hosts)
                await host.DisposeAsync();
        }

        [Fact]
        public async Task PublishAsync_PayloadOnAChannel_ReachesTheSubscriberOfAnotherInstance()
        {
            var publisher = Start();
            var subscriber = Start();
            var received = new Received();
            await Subscribe(subscriber, "notifications", received);

            await publisher.Signal.PublishAsync("notifications", "hello", Ct);

            (await received.NextAsync(Ct)).ShouldBe("hello");
        }

        [Fact]
        public async Task PublishAsync_PayloadOnAChannel_ReachesEverySubscriberOfEveryInstance()
        {
            var first = Start();
            var second = Start();
            var onFirst = new Received();
            var onSecond = new Received();
            var alsoOnSecond = new Received();
            await Subscribe(first, "notifications", onFirst);
            await Subscribe(second, "notifications", onSecond);
            await Subscribe(second, "notifications", alsoOnSecond);

            await first.Signal.PublishAsync("notifications", "hello", Ct);

            (await onFirst.NextAsync(Ct)).ShouldBe("hello");
            (await onSecond.NextAsync(Ct)).ShouldBe("hello");
            (await alsoOnSecond.NextAsync(Ct)).ShouldBe("hello");
        }

        [Fact]
        public async Task PublishAsync_Payloads_AreReceivedInOrderAndUnchanged()
        {
            var publisher = Start();
            var subscriber = Start();
            var received = new Received();
            await Subscribe(subscriber, "notifications", received);

            var payloads = new[] { "{\"id\":1}", "", "with spaces and é ü 日本", "3" };
            foreach (var payload in payloads)
                await publisher.Signal.PublishAsync("notifications", payload, Ct);

            foreach (var payload in payloads)
                (await received.NextAsync(Ct)).ShouldBe(payload);
        }

        [Fact]
        public async Task PublishAsync_OtherChannel_IsNotReceived()
        {
            var publisher = Start();
            var subscriber = Start();
            var received = new Received();
            await Subscribe(subscriber, "notifications", received);

            await publisher.Signal.PublishAsync("other", "hello", Ct);

            (await received.DrainAsync(Ct)).ShouldBeEmpty();
        }

        [Fact]
        public async Task PublishAsync_ChannelNameWithPatternCharacters_IsALiteralName()
        {
            var publisher = Start();
            var subscriber = Start();
            var received = new Received();
            await Subscribe(subscriber, "users:*", received);

            await publisher.Signal.PublishAsync("users:42", "hello", Ct);

            (await received.DrainAsync(Ct)).ShouldBeEmpty();
        }

        [Fact]
        public async Task SubscribeAsync_PublishedBeforeSubscribing_IsNeverReceived()
        {
            var publisher = Start();
            var subscriber = Start();
            var received = new Received();
            await publisher.Signal.PublishAsync("notifications", "early", Ct);

            await Subscribe(subscriber, "notifications", received);

            (await received.DrainAsync(Ct)).ShouldBeEmpty();
        }

        [Fact]
        public async Task SubscribeAsync_CallbackThatThrows_IsLoggedAndTheSubscriptionGoesOn()
        {
            var publisher = Start();
            var subscriber = Start();
            var attempts = new Received();
            await Subscribe(subscriber, "notifications", payload =>
            {
                attempts.Callback(payload);
                if (payload == "bad") throw new InvalidOperationException("boom");

                return Task.CompletedTask;
            });
            var received = new Received();
            await Subscribe(subscriber, "notifications", received);

            await publisher.Signal.PublishAsync("notifications", "bad", Ct);
            await publisher.Signal.PublishAsync("notifications", "good", Ct);

            (await received.NextAsync(Ct)).ShouldBe("bad");
            (await received.NextAsync(Ct)).ShouldBe("good");
            (await attempts.NextAsync(Ct)).ShouldBe("bad");
            (await attempts.NextAsync(Ct)).ShouldBe("good");
            var error = subscriber.Logs.Entries.ShouldHaveSingleItem();
            error.Level.ShouldBe(LogLevel.Error);
            error.Exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe("boom");
            error.Message.ShouldContain("notifications");
        }

        [Fact]
        public async Task SubscribeAsync_CallbackThatFailsAfterAwaiting_IsLoggedAndTheSubscriptionGoesOn()
        {
            var publisher = Start();
            var subscriber = Start();
            var received = new Received();
            await Subscribe(subscriber, "notifications", async payload =>
            {
                await Task.Delay(10, Ct);
                if (payload == "bad") throw new InvalidOperationException("late boom");
                await received.Callback(payload);
            });

            await publisher.Signal.PublishAsync("notifications", "bad", Ct);
            await publisher.Signal.PublishAsync("notifications", "good", Ct);

            (await received.NextAsync(Ct)).ShouldBe("good");
            subscriber.Logs.Entries.ShouldHaveSingleItem().Exception!.Message.ShouldBe("late boom");
        }

        [Fact]
        public async Task DisposeAsync_Subscription_StopsItsCallbackOnly()
        {
            var publisher = Start();
            var subscriber = Start();
            var stopped = new Received();
            var kept = new Received();
            var subscription = await subscriber.Signal.SubscribeAsync("notifications", stopped.Callback, Ct);
            await Subscribe(subscriber, "notifications", kept);

            await subscription.DisposeAsync();
            await publisher.Signal.PublishAsync("notifications", "hello", Ct);

            (await kept.NextAsync(Ct)).ShouldBe("hello");
            (await stopped.DrainAsync(Ct)).ShouldBeEmpty();
        }

        [Fact]
        public async Task DisposeAsync_SubscriptionOfAnotherChannel_LeavesTheOthersListening()
        {
            var publisher = Start();
            var subscriber = Start();
            var kept = new Received();
            var subscription = await subscriber.Signal.SubscribeAsync("one", new Received().Callback, Ct);
            await Subscribe(subscriber, "two", kept);

            await subscription.DisposeAsync();
            await publisher.Signal.PublishAsync("two", "hello", Ct);

            (await kept.NextAsync(Ct)).ShouldBe("hello");
        }

        [Fact]
        public async Task SubscribeAsync_AfterTheOnlySubscriptionWasDisposed_ListensAgain()
        {
            var publisher = Start();
            var subscriber = Start();
            var subscription = await subscriber.Signal.SubscribeAsync("notifications", new Received().Callback, Ct);
            await subscription.DisposeAsync();
            var received = new Received();
            await Subscribe(subscriber, "notifications", received);

            await publisher.Signal.PublishAsync("notifications", "again", Ct);

            (await received.NextAsync(Ct)).ShouldBe("again");
        }

        private SignalHost Start()
        {
            var host = SignalHost.Start(redis.ConnectionString);
            _hosts.Add(host);

            return host;
        }

        private async Task Subscribe(SignalHost host, string channel, Received received)
        {
            await Subscribe(host, channel, received.Callback);
        }

        private async Task Subscribe(SignalHost host, string channel, Func<string, Task> callback)
        {
            _subscriptions.Add(await host.Signal.SubscribeAsync(channel, callback, Ct));
        }
    }
}
