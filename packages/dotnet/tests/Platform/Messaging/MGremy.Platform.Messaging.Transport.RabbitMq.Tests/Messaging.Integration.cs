using System.Diagnostics;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using MGremy.Tests.Shared.Database;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests;

public sealed partial class MessagingTests
{
    /// <summary>
    /// The messaging from end to end: outbox in PostgreSQL, RabbitMQ, inbox, handlers. Every test has its database and
    /// its virtual host.
    /// </summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers, RabbitMqFixture rabbitMq) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly Recorder _recorder = new();
        private readonly List<WorkerHost> _workers = [];
        private TestDatabase _database = null!;
        private Broker _broker = null!;

        public async ValueTask InitializeAsync()
        {
            _database = await TestDatabase.CreateAsync(containers, Ct);
            _broker = await Broker.CreateAsync(rabbitMq, Ct);
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var worker in _workers)
                await worker.DisposeAsync();

            await _broker.DisposeAsync();
            await _database.DisposeAsync();
        }

        [Fact]
        public async Task Publish_Message_ReachesEveryHandlerOnceThenTheMessagesTheyPublish()
        {
            var worker = await StartWorkerAsync();

            await worker.PublishAsync(new AlphaMessage("Hello"), new AnonymousActor(), Ct);

            await Eventually.ShouldBeTrueAsync(() => _recorder.Handlings.Count >= 3, Ct);
            await Task.Delay(500, Ct);
            _recorder.Handlings.Select(x => (x.Handler, x.Title))
                .ShouldBe([("beta", "Hello"), ("gamma", "Hello"), ("alpha", "Hello")], ignoreOrder: true);
        }

        [Fact]
        public async Task Publish_ChainOfMessages_KeepsTheActorOfTheFirstOne()
        {
            var worker = await StartWorkerAsync();
            var userId = Guid.NewGuid();

            await worker.PublishAsync(new AlphaMessage("Hello"), new UserActor(userId), Ct);

            await Eventually.ShouldBeTrueAsync(() => _recorder.Handlings.Count >= 3, Ct);
            _recorder.Handlings.ShouldAllBe(x => x.Actor == $"user:{userId}");
        }

        [Fact]
        public async Task Publish_ChainOfMessages_KeepsTheTraceOfThePublisher()
        {
            using var listener = new ActivityListener
            {
                ShouldListenTo = x => x.Name == "MGremy.Platform.Messaging",
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
            };
            ActivitySource.AddActivityListener(listener);
            var worker = await StartWorkerAsync();
            using var request = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();

            await worker.PublishAsync(new AlphaMessage("Hello"), new AnonymousActor(), Ct);

            await Eventually.ShouldBeTrueAsync(() => _recorder.Handlings.Count >= 3, Ct);
            _recorder.Handlings.ShouldAllBe(x => x.TraceId == request.TraceId);
        }

        [Fact]
        public async Task Publish_TwoWorkers_HandleEachMessageOnceByEachHandler()
        {
            var first = await StartWorkerAsync();
            await StartWorkerAsync();
            var titles = Enumerable.Range(0, 20).Select(i => $"{i}").ToList();

            foreach (var title in titles)
                await first.PublishAsync(new AlphaMessage(title), new AnonymousActor(), Ct);

            await Eventually.ShouldBeTrueAsync(() => _recorder.Handlings.Count >= 60, Ct);
            await Task.Delay(1000, Ct);
            foreach (var handler in new[] { "alpha", "beta", "gamma" })
                _recorder.Handlings.Where(x => x.Handler == handler).Select(x => x.Title).ShouldBe(titles, ignoreOrder: true);
        }

        [Fact]
        public async Task Publish_BeforeAnyWorkerStarted_IsHandledOnceOneStarts()
        {
            var worker = new WorkerHost(_database.ConnectionString, _broker.ConnectionString, _recorder);
            _workers.Add(worker);
            await worker.CreateTablesAsync(Ct);

            await worker.PublishAsync(new AlphaMessage("Waiting"), new AnonymousActor(), Ct);
            await worker.StartAsync(Ct);

            await Eventually.ShouldBeTrueAsync(() => _recorder.Handlings.Count >= 3, Ct);
            _recorder.Handlings.ShouldAllBe(x => x.Title == "Waiting");
        }

        private async Task<WorkerHost> StartWorkerAsync()
        {
            var worker = new WorkerHost(_database.ConnectionString, _broker.ConnectionString, _recorder);
            _workers.Add(worker);

            if (_workers.Count == 1)
                await worker.CreateTablesAsync(Ct);

            await worker.StartAsync(Ct);

            return worker;
        }
    }
}
