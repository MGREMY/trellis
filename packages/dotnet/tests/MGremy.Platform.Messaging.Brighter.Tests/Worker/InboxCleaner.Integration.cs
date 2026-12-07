using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;

namespace MGremy.Platform.Messaging.Brighter.Tests.Worker;

public sealed partial class InboxCleanerTests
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
        public async Task Worker_MessagesHandledLongAgo_OnlyForgetsThem()
        {
            await _environment.ExecuteAsync(
                """
                INSERT INTO messaging.inbox (message_id, queue, handled_at)
                VALUES ('old', 'q', now() - interval '31 days'), ('recent', 'q', now() - interval '29 days')
                """,
                Ct);

            await _environment.StartAsync(MessagingHost.InMemory(_environment.Database), Ct);

            await Eventually.TrueAsync(async () => await _environment.CountAsync("messaging.inbox", Ct) == 1, Ct);
            (await _environment.QueryAsync("SELECT message_id FROM messaging.inbox", Ct)).ShouldBe(["recent"]);
        }
    }
}
