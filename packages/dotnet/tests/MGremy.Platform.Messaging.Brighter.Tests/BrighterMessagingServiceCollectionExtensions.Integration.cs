using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Platform.TestModules.Samples;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.DependencyInjection;
using Paramore.Brighter;

namespace MGremy.Platform.Messaging.Brighter.Tests;

public sealed partial class BrighterMessagingServiceCollectionExtensionsTests
{
    /// <summary>The in-memory transport, as the tests of an application use it. RabbitMQ is covered by the other classes.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly Script _script = new();
        private MessagingEnvironment _environment = null!;
        private MessagingHost _host = null!;

        public async ValueTask InitializeAsync()
        {
            _environment = await MessagingEnvironment.CreateAsync(containers, null, Ct);
            _host = await _environment.StartAsync(MessagingHost.InMemory(_environment.Database, new HostSetup { Script = _script }), Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _environment.DisposeAsync();
        }

        [Fact]
        public async Task AddInMemoryMessaging_ChainOfMessages_ReachesEveryHandlerOnceWithItsActor()
        {
            var user = new UserActor(Guid.NewGuid());
            _script.Work = async call =>
            {
                if (call.Handler != "alpha") return;

                // Saved by the platform, after the handler
                call.Db.Items.Add(new Item { Name = "by alpha" });
                await call.Services.GetRequiredService<IMessageBus>().SendAsync(new PurgeSamples(), Ct);
            };

            await _host.RunAsync(
                async (db, bus) =>
                {
                    await bus.PublishAsync(new SampleMessage(Guid.NewGuid()), Ct);
                    await db.SaveChangesAsync(Ct);
                },
                user);

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 3, Ct);
            _script.Calls.Select(x => $"{x.Handler} {x.Actor}").Order()
                .ShouldBe([$"alpha user:{user.UserId}", $"beta user:{user.UserId}", $"purge user:{user.UserId}"]);
            (await _environment.StateAsync(Ct)).ShouldBe((1, 2));
        }

        [Fact]
        public async Task AddInMemoryMessaging_HandlerAlwaysFails_RetriesThenUsesTheErrorQueueOfThisHandlerOnly()
        {
            _script.Work = call => call.Handler == "alpha" ? throw new InvalidOperationException("no") : Task.CompletedTask;

            await _host.PublishAsync(Ct, Guid.NewGuid());

            var bus = _host.Host.Services.GetRequiredService<InternalBus>();
            await Eventually.TrueAsync(() => bus.Stream(new RoutingKey($"{AlphaHandler.Queue}.errors")).Count() == 1, Ct);
            _script.Calls.Count(x => x.Handler == "alpha").ShouldBe(1 + MessagingSetup.Retries);
            _script.Calls.Count(x => x.Handler == "beta").ShouldBe(1);
            (await _environment.QueryAsync("SELECT queue FROM messaging.inbox", Ct)).ShouldBe([BetaHandler.Queue]);
        }
    }
}
