using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Tests.TestInfrastructure;

namespace MGremy.Platform.Messaging.Tests.Sending;

public sealed partial class OutboxSenderTests
{
    /// <summary>
    /// The outbox waits a whole hour between two batches that were not full: whatever is sent during a test was sent
    /// without waiting.
    /// </summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Start_MessagesWaiting_AreSentAndCompletedInTheirOrder()
        {
            await using var host = Host(batchSize: 10);
            var messages = Seed(host, 3);

            await host.StartAsync(Ct);

            await Eventually.ShouldBeTrueAsync(() => host.Outbox.Completed.Count == 3, Ct);
            host.Transport.Sent.ShouldBe(messages);
            host.Outbox.Completed.ShouldBe(messages.Select(x => x.Id));
        }

        [Fact]
        public async Task Start_FullBatches_SendsTheNextOneWithoutWaiting()
        {
            await using var host = Host(batchSize: 2);
            var messages = Seed(host, 5);

            await host.StartAsync(Ct);

            await Eventually.ShouldBeTrueAsync(() => host.Transport.Sent.Count == 5, Ct);
            host.Transport.Sent.ShouldBe(messages);
        }

        [Fact]
        public async Task Start_BrokerRefusesAMessage_CompletesOnlyTheOnesSentBefore()
        {
            await using var host = Host(batchSize: 10);
            var messages = Seed(host, 3);
            host.Transport.FailOn = messages[1].Id;

            await host.StartAsync(Ct);

            await Eventually.ShouldBeTrueAsync(() => host.Outbox.Completed.Count == 1, Ct);
            host.Outbox.Completed.ShouldBe([messages[0].Id]);
            host.Transport.Sent.ShouldBe([messages[0]]);
        }

        private static MessagingHost Host(int batchSize)
        {
            return new MessagingHost(o =>
            {
                o.BatchSize = batchSize;
                o.SendInterval = TimeSpan.FromHours(1);
            });
        }

        private static List<OutgoingMessage> Seed(MessagingHost host, int count)
        {
            var messages = Enumerable.Range(0, count)
                .Select(i => new OutgoingMessage(
                    Guid.CreateVersion7(),
                    "alpha",
                    "alpha.alpha-message",
                    $$"""{"title":"{{i}}"}""",
                    "anonymous",
                    null,
                    DateTimeOffset.UtcNow))
                .ToList();

            foreach (var message in messages)
                host.Outbox.Pending.Enqueue(message);

            return messages;
        }
    }
}
