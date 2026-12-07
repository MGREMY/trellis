using System.Text;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Platform.TestModules.Samples;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;

namespace MGremy.Platform.Messaging.Brighter.Tests.Worker;

public sealed partial class MessageProcessorTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers, RabbitMqFixture rabbitMq) : IAsyncLifetime
    {
        private const string AlphaErrors = $"{AlphaHandler.Queue}.errors";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private static readonly HostSetup OnlyAlpha = new() { Enabled = ["Samples", "Alpha"] };

        private readonly Script _script = new();
        private MessagingEnvironment _environment = null!;
        private bool _broken;

        public async ValueTask InitializeAsync()
        {
            _environment = await MessagingEnvironment.CreateAsync(containers, rabbitMq, Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _environment.DisposeAsync();
        }

        [Fact]
        public async Task Worker_MessageOfAnApi_ReachesTheQueueOfEachHandler()
        {
            var api = await _environment.StartApiAsync(Ct);
            await _environment.StartWorkerAsync(Ct, new HostSetup { Script = _script });
            var id = Guid.NewGuid();

            await api.PublishAsync(Ct, id);

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 2, Ct);
            _script.Calls.Select(x => (x.Handler, x.Id)).Order().ShouldBe([("alpha", id), ("beta", id)]);
            (await _environment.BindingsAsync("samples", Ct)).ShouldBe(
            [
                "alpha.on.samples.sample-message <- samples.sample-message",
                "beta.on.samples.sample-message <- samples.sample-message",
                "samples.on.samples.purge-samples <- samples.purge-samples",
            ]);
        }

        [Fact]
        public async Task Worker_MessageSent_IsPersistentInADurableQueue()
        {
            await _environment.StartWorkerAsync(Ct, OnlyAlpha);
            BasicGetResult? received = null;

            await _environment.WithChannelAsync(
                async channel =>
                {
                    // Fails when an exchange or a queue is not durable
                    await channel.ExchangeDeclareAsync("samples", ExchangeType.Direct, durable: true, cancellationToken: Ct);
                    await channel.QueueDeclareAsync("copy", durable: true, exclusive: false, autoDelete: false, cancellationToken: Ct);
                    await channel.QueueBindAsync("copy", "samples", "samples.sample-message", cancellationToken: Ct);
                    var api = await _environment.StartApiAsync(Ct);
                    await api.PublishAsync(Ct, Guid.NewGuid());

                    await Eventually.TrueAsync(async () => (received = await channel.BasicGetAsync("copy", true, Ct)) is not null, Ct);
                },
                Ct);

            received!.BasicProperties.Persistent.ShouldBeTrue();
            (await _environment.ControlAsync(Ct, "list_queues", "-p", new Uri(_environment.RabbitMq).AbsolutePath[1..], "--no-table-headers", "name", "durable"))
                .ShouldNotContain("false");
        }

        [Fact]
        public async Task Worker_HandlerPublishing_KeepsTheActorAlongTheChain()
        {
            var api = await _environment.StartApiAsync(Ct);
            _script.Work = async call =>
            {
                if (call.Handler == "alpha") await call.Services.GetRequiredService<IMessageBus>().SendAsync(new PurgeSamples(), Ct);
            };
            await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });
            var user = Guid.NewGuid();

            await api.RunAsync(
                async (db, bus) =>
                {
                    await bus.PublishAsync(new SampleMessage(Guid.NewGuid()), Ct);
                    await db.SaveChangesAsync(Ct);
                },
                new UserActor(user));

            await Eventually.TrueAsync(() => _script.Calls.Count == 2, Ct);
            _script.Calls.Select(x => (x.Handler, x.Actor)).ShouldBe([("alpha", $"user:{user}"), ("purge", $"user:{user}")]);
        }

        [Fact]
        public async Task Worker_MalformedActor_IsAnonymousWithAWarning()
        {
            var worker = await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });

            await SendRawAsync($$"""{"id":"{{Guid.NewGuid()}}"}""", new BasicProperties
            {
                MessageId = "1",
                Headers = new Dictionary<string, object?> { ["initiated-by"] = "user:42" },
            });

            await Eventually.TrueAsync(() => _script.Calls.Count == 1, Ct);
            _script.Calls[0].Actor.ShouldBe("anonymous");
            worker.Logs.ShouldContain(x => x.StartsWith("Warning") && x.Contains("'user:42'"));
        }

        [Fact]
        public async Task Worker_DuplicateMessage_IsHandledOnceByEachHandler()
        {
            await _environment.StartWorkerAsync(Ct, new HostSetup { Script = _script });
            var id = Guid.NewGuid();

            for (var i = 0; i < 3; i++)
                await SendRawAsync($$"""{"id":"{{id}}"}""", new BasicProperties { MessageId = "same" });
            await SendRawAsync($$"""{"id":"{{id}}"}""", new BasicProperties { MessageId = "last" });

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox WHERE message_id = 'last'", Ct) == 2, Ct);
            _script.Calls.GroupBy(x => x.Handler).Select(x => (x.Key, x.Count())).Order().ShouldBe([("alpha", 2), ("beta", 2)]);
        }

        [Fact]
        public async Task Worker_HandlerFailsOnce_IsRunAgainInANewScopeAndLeavesNothingOfTheFailure()
        {
            var api = await _environment.StartApiAsync(Ct);
            _script.Work = async call =>
            {
                call.Db.Items.Add(new Item { Name = $"attempt {_script.Calls.Count}" });
                await call.Services.GetRequiredService<IMessageBus>().PublishAsync(new PurgeSamples(), Ct);
                await call.Db.SaveChangesAsync(Ct);

                if (_script.Calls.Count == 1) throw new InvalidOperationException("once");
            };
            var setup = new HostSetup { Enabled = ["Alpha"], Script = _script };
            await _environment.StartWorkerAsync(Ct, setup);

            await api.PublishAsync(Ct, Guid.NewGuid());

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 1, Ct);
            _script.Calls.Count.ShouldBe(2);
            _script.Calls[0].Services.ShouldNotBeSameAs(_script.Calls[1].Services);
            (await _environment.QueryAsync("SELECT name FROM items", Ct)).ShouldBe(["attempt 2"]);
            (await _environment.CountAsync("messaging.outbox WHERE topic = 'samples.purge-samples'", Ct)).ShouldBe(1);
        }

        [Fact]
        public async Task Worker_HandlerAlwaysFails_MovesTheMessageToTheErrorQueueAndGoesOn()
        {
            var api = await _environment.StartApiAsync(Ct);
            var (bad, good) = (Guid.NewGuid(), Guid.NewGuid());
            _script.Work = call => call.Id == bad ? throw new InvalidOperationException("always") : Task.CompletedTask;
            var worker = await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });

            // The good one waits behind the bad one: two messages saved together have no order
            await api.PublishAsync(Ct, bad);
            await Eventually.TrueAsync(() => _script.Calls.Count == 1, Ct);
            await api.PublishAsync(Ct, good);

            await Eventually.TrueAsync(() => _script.Calls.Any(x => x.Id == good), Ct);
            _script.Calls.Count(x => x.Id == bad).ShouldBe(1 + MessagingSetup.Retries);
            (await _environment.CountAsync("messaging.inbox", Ct)).ShouldBeLessThanOrEqualTo(1);
            worker.Logs.ShouldContain(x => x.StartsWith("Error") && x.Contains(AlphaErrors) && x.Contains("always"));
            await _environment.WithChannelAsync(
                async channel => Encoding.UTF8.GetString((await channel.BasicGetAsync(AlphaErrors, false, Ct))!.Body.Span).ShouldContain(bad.ToString()),
                Ct);
        }

        // Outside the handler, where Brighter would acknowledge the message and lose it
        [Fact]
        public async Task Worker_HandlerCannotBeCreated_MovesTheMessageToTheErrorQueue()
        {
            await _environment.StartWorkerAsync(Ct, OnlyAlpha with
            {
                Script = _script,
                Database = _ => { if (_broken) throw new InvalidOperationException("no options"); },
            });
            _broken = true;

            await SendRawAsync($$"""{"id":"{{Guid.NewGuid()}}"}""", new BasicProperties { MessageId = "1" });

            await Eventually.TrueAsync(async () => (await _environment.QueuesAsync(Ct))[AlphaErrors] == 1, Ct);
            _script.Calls.ShouldBeEmpty();
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("null")]
        [InlineData("""{"id":"not a guid"}""")]
        [InlineData("")]
        public async Task Worker_UnreadableBody_GoesToTheErrorQueueWithoutRetry(string body)
        {
            await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });

            await SendRawAsync(body, new BasicProperties { MessageId = "1" });
            await SendRawAsync($$"""{"id":"{{Guid.NewGuid()}}"}""", new BasicProperties { MessageId = "2" });

            await Eventually.TrueAsync(() => _script.Calls.Count == 1, Ct, 5);
            (await _environment.QueuesAsync(Ct)).ShouldBe(
                new Dictionary<string, int> { [AlphaHandler.Queue] = 0, [AlphaErrors] = 1, [PurgeHandler.Queue] = 0, [$"{PurgeHandler.Queue}.errors"] = 0 },
                ignoreOrder: true);
        }

        [Fact]
        public async Task Worker_LostBetweenTheWorkAndTheCommit_TheMessageIsHandledOnceByAnother()
        {
            var api = await _environment.StartApiAsync(Ct);
            var working = new TaskCompletionSource();
            var lost = new TaskCompletionSource();
            _script.Work = async call =>
            {
                call.Db.Items.Add(new Item { Name = $"call {_script.Calls.Count}" });
                await call.Db.SaveChangesAsync(Ct);
                if (_script.Calls.Count > 1) return;

                working.SetResult();
                await lost.Task;
            };
            var kill = await _environment.StartMortalWorkerAsync(Ct, OnlyAlpha with { Script = _script });
            await api.PublishAsync(Ct, Guid.NewGuid());
            await working.Task.WaitAsync(TimeSpan.FromSeconds(30), Ct);

            // What a killed process does: its connections close, the database rolls back and the broker delivers again
            await _environment.ExecuteAsync(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE state = 'idle in transaction' AND datname = current_database()", Ct);
            await kill();
            try
            {
                await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });
                await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 1, Ct);
            }
            finally
            {
                lost.SetResult();
            }

            await Eventually.TrueAsync(async () => (await _environment.QueuesAsync(Ct))[AlphaHandler.Queue] == 0, Ct);
            (await _environment.QueryAsync("SELECT name FROM items", Ct)).ShouldBe(["call 2"]);
        }

        [Fact]
        public async Task Worker_Stopped_FinishesTheCurrentMessageAndKeepsTheOthers()
        {
            var api = await _environment.StartApiAsync(Ct);
            var working = new TaskCompletionSource();
            _script.Work = async call =>
            {
                working.TrySetResult();
                await Task.Delay(2000, Ct);
                call.Db.Items.Add(new Item { Name = call.Id.ToString() });
            };
            var worker = await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });
            await api.PublishAsync(Ct, Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray());
            await working.Task.WaitAsync(TimeSpan.FromSeconds(30), Ct);

            await worker.Host.StopAsync(Ct);

            var handled = await _environment.CountAsync("items", Ct);
            handled.ShouldBeInRange(1, 2);
            handled.ShouldBe(_script.Calls.Count);

            _script.Work = _ => Task.CompletedTask;
            await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });
            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 4, Ct);
            _script.Calls.Count.ShouldBe(4);
        }

        [Fact]
        public async Task Worker_StoppedWhileAMessageWaitsForItsRetry_PutsItBackInItsQueue()
        {
            var api = await _environment.StartApiAsync(Ct);
            _script.Work = _ => throw new InvalidOperationException("not now");
            var worker = await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });
            await api.PublishAsync(Ct, Guid.NewGuid());
            await Eventually.TrueAsync(() => _script.Calls.Count == 1, Ct);

            await worker.DisposeAsync();

            await Eventually.TrueAsync(async () => (await _environment.QueuesAsync(Ct))[AlphaHandler.Queue] == 1, Ct);
            (await _environment.QueuesAsync(Ct))[AlphaErrors].ShouldBe(0);
        }

        [Theory]
        [InlineData(null, 1)]
        [InlineData("3", 3)]
        public async Task Worker_Parallelism_IsTheOneOfTheConfiguration(string? parallelism, int expected)
        {
            var api = await _environment.StartApiAsync(Ct);
            var (current, highest) = (0, 0);
            _script.Work = async _ =>
            {
                InterlockedMax(ref highest, Interlocked.Increment(ref current));
                await Task.Delay(500, Ct);
                Interlocked.Decrement(ref current);
            };
            await _environment.StartWorkerAsync(Ct, OnlyAlpha with
            {
                Script = _script,
                Settings = new Dictionary<string, string?> { ["Modules:Alpha:Consumers:SampleMessage:Parallelism"] = parallelism },
            });

            await api.PublishAsync(Ct, Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToArray());

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 9, Ct);
            highest.ShouldBe(expected);
        }

        // Shorter and longer than what Brighter retries by itself, with a message being handled
        [Theory]
        [InlineData(0)]
        [InlineData(25)]
        public async Task Worker_BrokerDownForAWhile_HandlesEverythingOnceItIsBack(int seconds)
        {
            var api = await _environment.StartApiAsync(Ct);
            var working = new TaskCompletionSource();
            _script.Work = async _ =>
            {
                working.TrySetResult();
                await Task.Delay(1000, Ct);
            };
            await _environment.StartWorkerAsync(Ct, OnlyAlpha with { Script = _script });
            await api.PublishAsync(Ct, Guid.NewGuid());
            await working.Task.WaitAsync(TimeSpan.FromSeconds(30), Ct);

            await _environment.ControlAsync(Ct, "stop_app");
            try
            {
                await api.PublishAsync(Ct, Guid.NewGuid());
                await Task.Delay(TimeSpan.FromSeconds(seconds), Ct);
            }
            finally
            {
                await _environment.ControlAsync(CancellationToken.None, "start_app");
            }

            await api.PublishAsync(Ct, Guid.NewGuid());
            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 3, Ct, 60);
            (await _environment.CountAsync("messaging.outbox WHERE dispatched IS NULL", Ct)).ShouldBe(0);
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int seen;
            while ((seen = Volatile.Read(ref target)) < value && Interlocked.CompareExchange(ref target, value, seen) != seen)
            {
            }
        }

        private Task SendRawAsync(string body, BasicProperties properties)
        {
            return _environment.WithChannelAsync(
                async channel => await channel.BasicPublishAsync(
                    "samples", "samples.sample-message", true, properties, Encoding.UTF8.GetBytes(body), Ct),
                Ct);
        }
    }
}
