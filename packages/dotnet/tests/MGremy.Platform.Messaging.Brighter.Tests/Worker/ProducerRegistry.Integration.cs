using System.Collections.Concurrent;
using System.Text;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MGremy.Platform.Messaging.Brighter.Tests.Worker;

public sealed partial class ProducerRegistryTests
{
    /// <summary>What the Workers send, observed by a queue of the test.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers, RabbitMqFixture rabbitMq) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private MessagingEnvironment _environment = null!;

        public async ValueTask InitializeAsync()
        {
            _environment = await MessagingEnvironment.CreateAsync(containers, rabbitMq, Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _environment.DisposeAsync();
        }

        // The Worker does not declare the samples module: it only knows the name of the message
        [Fact]
        public async Task Sweep_MessageOfAModuleUnknownToTheWorker_IsSentToItsExchange()
        {
            await ListenAsync(async received =>
            {
                var api = await _environment.StartApiAsync(Ct);
                await _environment.StartWorkerAsync(Ct, new HostSetup { Enabled = ["Alpha"], DeclareSamples = false });
                var id = Guid.NewGuid();

                await api.PublishAsync(Ct, id);

                await Eventually.TrueAsync(() => received.Count == 1, Ct);
                received.Single().ShouldContain(id.ToString());
                await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.outbox WHERE dispatched IS NULL", Ct) == 0, Ct);
            });
        }

        // One exchange of the wrong type, one queue that refuses: the broker accepts neither message
        [Fact]
        public async Task Sweep_MessagesTheBrokerRefuses_StayInTheOutboxAndDoNotBlockTheOthers()
        {
            await ListenAsync(async received =>
            {
                await _environment.WithChannelAsync(
                    async channel =>
                    {
                        await channel.ExchangeDeclareAsync("broken", ExchangeType.Fanout, durable: true, cancellationToken: Ct);
                        await channel.ExchangeDeclareAsync("full", ExchangeType.Direct, durable: true, cancellationToken: Ct);
                        await channel.QueueDeclareAsync(
                            "full", true, false, false,
                            new Dictionary<string, object?> { ["x-max-length"] = 0, ["x-overflow"] = "reject-publish" },
                            cancellationToken: Ct);
                        await channel.QueueBindAsync("full", "full", "full.message", cancellationToken: Ct);
                    },
                    Ct);
                var api = await _environment.StartApiAsync(Ct);
                await api.PublishAsync(Ct, Guid.NewGuid());
                await CopyToAsync("broken.message");
                await CopyToAsync("full.message");
                await _environment.StartWorkerAsync(Ct, new HostSetup { Enabled = ["Samples"] });
                await Eventually.TrueAsync(() => received.Count == 1, Ct);

                await api.PublishAsync(Ct, Guid.NewGuid());

                await Eventually.TrueAsync(() => received.Count == 2, Ct);
                // A message is marked as sent just after the broker has it
                await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.outbox WHERE dispatched IS NULL", Ct) == 2, Ct);
                (await _environment.QueryAsync("SELECT topic FROM messaging.outbox WHERE dispatched IS NULL ORDER BY topic", Ct))
                    .ShouldBe(["broken.message", "full.message"]);
            });
        }

        [Fact]
        public async Task Sweep_TwoWorkers_SendAndHandleEachMessageOnce()
        {
            const int count = 1000;
            var script = new Script();

            await ListenAsync(async received =>
            {
                var api = await _environment.StartApiAsync(Ct);
                var setup = new HostSetup { Enabled = ["Samples", "Alpha"], Script = script };
                var workers = await Task.WhenAll(_environment.StartWorkerAsync(Ct, setup), _environment.StartWorkerAsync(Ct, setup));
                var ids = Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToArray();

                foreach (var batch in ids.Chunk(50))
                    await api.PublishAsync(Ct, batch);

                await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == count, Ct, 90);
                await Task.Delay(2000, Ct);
                received.Count.ShouldBe(count);
                script.Calls.Select(x => x.Id).ShouldBe(ids, ignoreOrder: true);
                workers.SelectMany(x => x.Logs).ShouldNotContain(x => x.Contains("already handled"));
            });
        }

        [Fact]
        public async Task Sweep_ApiOnly_SendsNothing()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.PublishAsync(Ct, Guid.NewGuid());
            await Task.Delay(3000, Ct);

            (await _environment.CountAsync("messaging.outbox WHERE dispatched IS NULL", Ct)).ShouldBe(1);
            (await _environment.QueuesAsync(Ct)).ShouldBeEmpty();
        }

        // The second pass of the archiver, 15 seconds after the first one
        [Fact]
        public async Task Archive_MessagesSentLongAgo_AreDeletedFromTheOutbox()
        {
            var api = await _environment.StartApiAsync(Ct);
            await _environment.StartWorkerAsync(Ct);
            await api.PublishAsync(Ct, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.outbox WHERE dispatched IS NULL", Ct) == 0, Ct);

            await _environment.ExecuteAsync("UPDATE messaging.outbox SET dispatched = now() - interval '2 hours' WHERE id <= 2", Ct);

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.outbox", Ct) == 1, Ct);
        }

        private async Task CopyToAsync(string topic)
        {
            await _environment.ExecuteAsync(
                $"""
                 INSERT INTO messaging.outbox (messageid, topic, messagetype, timestamp, contenttype, headerbag, body, source)
                 SELECT '{topic}', '{topic}', messagetype, timestamp, contenttype, headerbag, body, source FROM messaging.outbox ORDER BY id LIMIT 1
                 """,
                Ct);
        }

        private Task ListenAsync(Func<ConcurrentQueue<string>, Task> test)
        {
            var received = new ConcurrentQueue<string>();

            return _environment.WithChannelAsync(
                async channel =>
                {
                    await channel.ExchangeDeclareAsync("samples", ExchangeType.Direct, durable: true, cancellationToken: Ct);
                    await channel.QueueDeclareAsync("copy", true, false, false, cancellationToken: Ct);
                    await channel.QueueBindAsync("copy", "samples", "samples.sample-message", cancellationToken: Ct);
                    var consumer = new AsyncEventingBasicConsumer(channel);
                    consumer.ReceivedAsync += (_, x) =>
                    {
                        received.Enqueue(Encoding.UTF8.GetString(x.Body.Span));

                        return Task.CompletedTask;
                    };
                    await channel.BasicConsumeAsync("copy", autoAck: true, consumer, Ct);

                    await test(received);
                },
                Ct);
        }
    }
}
