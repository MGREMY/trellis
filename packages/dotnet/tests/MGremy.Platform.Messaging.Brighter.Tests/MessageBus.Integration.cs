using System.Diagnostics;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Platform.TestModules.Samples;
using MGremy.Tests.Shared.Containers;

namespace MGremy.Platform.Messaging.Brighter.Tests;

public sealed partial class MessageBusTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private MessagingEnvironment _environment = null!;

        public async ValueTask InitializeAsync()
        {
            _environment = await MessagingEnvironment.CreateAsync(containers, null, Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _environment.DisposeAsync();
        }

        [Fact]
        public async Task PublishAsync_ModuleDisabled_StillPublishes()
        {
            var api = await _environment.StartApiAsync(Ct, new HostSetup { Enabled = ["Alpha"] });
            var id = Guid.NewGuid();

            await api.PublishAsync(Ct, id);

            (await _environment.QueryAsync("SELECT topic || ' ' || body FROM messaging.outbox", Ct))
                .ShouldBe([$$"""samples.sample-message {"id":"{{id}}"}"""]);
        }

        [Fact]
        public async Task SendAsync_ModuleActive_Sends()
        {
            var api = await _environment.StartApiAsync(Ct, new HostSetup { Enabled = ["Samples"] });

            await SendAsync(api);

            (await TopicsAsync()).ShouldBe(["samples.purge-samples"]);
        }

        [Fact]
        public async Task SendAsync_ModuleRemote_Sends()
        {
            var api = await _environment.StartApiAsync(Ct, new HostSetup { Enabled = ["Samples"], RemoteSamples = true });

            await SendAsync(api);

            (await TopicsAsync()).ShouldBe(["samples.purge-samples"]);
        }

        [Fact]
        public async Task SendAsync_ModuleDisabled_ThrowsNamingIt()
        {
            var api = await _environment.StartApiAsync(Ct, new HostSetup { Enabled = ["Alpha"] });

            (await Should.ThrowAsync<InvalidOperationException>(() => SendAsync(api))).Message.ShouldContain("'samples'");

            (await TopicsAsync()).ShouldBeEmpty();
        }

        [Fact]
        public async Task PublishAsync_Actor_IsTheOneOfThePublication()
        {
            var api = await _environment.StartApiAsync(Ct);
            var user = Guid.NewGuid();

            foreach (var actor in new Actor[] { new UserActor(user), new SystemActor("samples.purge"), new AnonymousActor() })
                await api.RunAsync(
                    async (db, bus) =>
                    {
                        await bus.PublishAsync(new SampleMessage(Guid.NewGuid()), Ct);
                        await db.SaveChangesAsync(Ct);
                    },
                    actor);

            (await _environment.QueryAsync("SELECT headerbag::json ->> 'initiated-by' FROM messaging.outbox ORDER BY id", Ct))
                .ShouldBe([$"user:{user}", "system:samples.purge", "anonymous"]);
        }

        [Fact]
        public async Task PublishAsync_InATrace_StoresIt()
        {
            var api = await _environment.StartApiAsync(Ct);

            using var request = new Activity("request").Start();
            await api.PublishAsync(Ct, Guid.NewGuid());

            (await _environment.QueryAsync("SELECT traceparent FROM messaging.outbox", Ct)).ShouldBe([request.Id!]);
        }

        private Task SendAsync(MessagingHost host)
        {
            return host.RunAsync(async (db, bus) =>
            {
                await bus.SendAsync(new PurgeSamples(), Ct);
                await db.SaveChangesAsync(Ct);
            });
        }

        private Task<List<string>> TopicsAsync()
        {
            return _environment.QueryAsync("SELECT topic FROM messaging.outbox ORDER BY id", Ct);
        }
    }
}
