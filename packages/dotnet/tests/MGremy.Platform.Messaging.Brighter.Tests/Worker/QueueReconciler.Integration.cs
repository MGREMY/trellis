using System.Text;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace MGremy.Platform.Messaging.Brighter.Tests.Worker;

public sealed partial class QueueReconcilerTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers, RabbitMqFixture rabbitMq) : IAsyncLifetime
    {
        private const string BetaErrors = $"{BetaHandler.Queue}.errors";
        private const string BetaBinding = $"{BetaHandler.Queue} <- samples.sample-message";

        private static readonly HostSetup WithoutBeta = new() { Enabled = ["Samples", "Alpha"] };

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

        [Fact]
        public async Task Start_ModuleDisabledWithAnEmptyQueue_DeletesIt()
        {
            await RunOnceAsync(new HostSetup());
            (await KnownAsync()).ShouldContain(BetaHandler.Queue);

            var worker = await _environment.StartWorkerAsync(Ct, WithoutBeta);

            (await _environment.QueuesAsync(Ct)).Keys.ShouldBe(
                [AlphaHandler.Queue, $"{AlphaHandler.Queue}.errors", PurgeHandler.Queue, $"{PurgeHandler.Queue}.errors"], ignoreOrder: true);
            (await KnownAsync()).ShouldBe([AlphaHandler.Queue, PurgeHandler.Queue]);
            (await HealthAsync(worker)).Status.ShouldBe(HealthStatus.Healthy);
        }

        [Fact]
        public async Task Start_ModuleDisabledWithMessages_UnbindsTheQueueThenHandlesThemOnceEnabledAgain()
        {
            await RunOnceAsync(new HostSetup());
            var waiting = Guid.NewGuid();
            await _environment.WithChannelAsync(
                async channel => await channel.BasicPublishAsync(
                    "", BetaHandler.Queue, true, new BasicProperties { MessageId = "waiting", Persistent = true },
                    Encoding.UTF8.GetBytes($$"""{"id":"{{waiting}}"}"""), Ct),
                Ct);

            // Disabled
            var api = await _environment.StartApiAsync(Ct);
            var script = new Script();
            var worker = await _environment.StartWorkerAsync(Ct, WithoutBeta with { Script = script });

            (await _environment.BindingsAsync("samples", Ct)).ShouldNotContain(BetaBinding);
            var health = await HealthAsync(worker);
            health.Status.ShouldBe(HealthStatus.Degraded);
            health.Entries["messaging"].Description!.ShouldContain(BetaHandler.Queue);
            worker.Logs.ShouldContain(x => x.StartsWith("Warning") && x.Contains(BetaHandler.Queue));

            await api.PublishAsync(Ct, Guid.NewGuid());
            await Eventually.TrueAsync(() => script.Calls.Count == 1, Ct);
            (await _environment.QueuesAsync(Ct))[BetaHandler.Queue].ShouldBe(1);
            await worker.DisposeAsync();

            // Still disabled at the next start: nothing changes
            await RunOnceAsync(WithoutBeta);
            (await _environment.QueuesAsync(Ct))[BetaHandler.Queue].ShouldBe(1);

            // Enabled again
            script = new Script();
            worker = await _environment.StartWorkerAsync(Ct, new HostSetup { Script = script });
            await Eventually.TrueAsync(() => script.Calls.Any(x => x.Handler == "beta" && x.Id == waiting), Ct);
            (await _environment.BindingsAsync("samples", Ct)).ShouldContain(BetaBinding);
            (await HealthAsync(worker)).Status.ShouldBe(HealthStatus.Healthy);

            var next = Guid.NewGuid();
            await api.PublishAsync(Ct, next);
            await Eventually.TrueAsync(() => script.Calls.Any(x => x.Handler == "beta" && x.Id == next), Ct);
        }

        [Fact]
        public async Task Start_ModuleDisabledWithErrors_KeepsItsErrorQueueAndStaysDegraded()
        {
            await RunOnceAsync(new HostSetup());
            await _environment.WithChannelAsync(
                async channel => await channel.BasicPublishAsync("", BetaErrors, true, new BasicProperties { Persistent = true }, new byte[] { 1 }, Ct), Ct);

            for (var i = 0; i < 2; i++)
            {
                var worker = await _environment.StartWorkerAsync(Ct, WithoutBeta);

                var queues = await _environment.QueuesAsync(Ct);
                queues.ShouldNotContainKey(BetaHandler.Queue);
                queues[BetaErrors].ShouldBe(1);
                (await HealthAsync(worker)).Entries["messaging"].Description!.ShouldContain(BetaErrors);
                await worker.DisposeAsync();
            }

            await _environment.WithChannelAsync(async channel => await channel.QueuePurgeAsync(BetaErrors, Ct), Ct);
            (await HealthAsync(await _environment.StartWorkerAsync(Ct, WithoutBeta))).Status.ShouldBe(HealthStatus.Healthy);
            (await KnownAsync()).ShouldNotContain(BetaHandler.Queue);
        }

        // A deployment in progress, or Workers with different modules by mistake
        [Fact]
        public async Task Start_QueueUsedByAnotherWorker_IsLeftAlone()
        {
            var script = new Script();
            var api = await _environment.StartApiAsync(Ct);
            await _environment.StartWorkerAsync(Ct, new HostSetup { Script = script });

            var second = await _environment.StartWorkerAsync(Ct, WithoutBeta);

            (await HealthAsync(second)).Entries["messaging"].Description!.ShouldContain("another Worker");
            await api.PublishAsync(Ct, Guid.NewGuid());
            await Eventually.TrueAsync(() => script.Calls.Any(x => x.Handler == "beta"), Ct);
        }

        // Saved before the first Worker ever started: sent before the queues exist, it would be lost
        [Fact]
        public async Task Start_MessagesAlreadyWaiting_AreSentOnceTheQueuesExist()
        {
            var api = await _environment.StartApiAsync(Ct);
            await api.PublishAsync(Ct, Guid.NewGuid());
            var script = new Script();

            await _environment.StartWorkerAsync(Ct, new HostSetup { Script = script });

            await Eventually.TrueAsync(() => script.Calls.Count == 2, Ct);
        }

        private async Task RunOnceAsync(HostSetup setup)
        {
            await (await _environment.StartWorkerAsync(Ct, setup)).DisposeAsync();
        }

        private static Task<HealthReport> HealthAsync(MessagingHost host)
        {
            return host.Host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(Ct);
        }

        private Task<List<string>> KnownAsync()
        {
            return _environment.QueryAsync("SELECT queue FROM messaging.known_queues ORDER BY queue", Ct);
        }
    }
}
