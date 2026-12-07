using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.Hosting;
using Paramore.Brighter.Outbox.PostgreSql;

namespace MGremy.Platform.Messaging.Brighter.Tests;

public sealed partial class MessagingStartupCheckTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private MessagingEnvironment _environment = null!;

        public async ValueTask InitializeAsync()
        {
            _environment = await MessagingEnvironment.CreateAsync(containers, null, Ct, createTables: false);
        }

        public ValueTask DisposeAsync()
        {
            return _environment.DisposeAsync();
        }

        [Fact]
        public async Task Start_TablesMissing_RefusesPointingToTheScript()
        {
            foreach (var host in Hosts(new HostSetup()))
            {
                var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

                exception.Problems.ShouldHaveSingleItem().ShouldContain("(outbox, inbox, known_queues)");
                exception.Message.ShouldContain("messaging-postgresql.sql");
            }
        }

        [Fact]
        public async Task Start_OneTableMissing_NamesOnlyIt()
        {
            await _environment.CreateTablesAsync(Ct);
            await _environment.ExecuteAsync("DROP TABLE messaging.inbox", Ct);

            foreach (var host in Hosts(new HostSetup()))
                (await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct)))
                    .Problems.ShouldHaveSingleItem().ShouldContain("(inbox)");
        }

        [Fact]
        public async Task Start_RetryingExecutionStrategy_RefusesSayingWhy()
        {
            await _environment.CreateTablesAsync(Ct);

            foreach (var host in Hosts(new HostSetup { RetryOnFailure = true }))
            {
                var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

                exception.Problems.ShouldHaveSingleItem().ShouldContain("AppDbContext uses a retrying execution strategy: remove EnableRetryOnFailure");
                exception.Message.ShouldContain("transaction");
            }
        }

        [Fact]
        public async Task Script_RunTwice_KeepsTheTablesAndTheirRows()
        {
            await _environment.CreateTablesAsync(Ct);
            await _environment.ExecuteAsync("INSERT INTO messaging.inbox (message_id, queue) VALUES ('1', 'q')", Ct);

            await _environment.CreateTablesAsync(Ct);

            (await _environment.CountAsync("messaging.inbox", Ct)).ShouldBe(1);
            (await _environment.QueryAsync("SELECT table_name::text FROM information_schema.tables WHERE table_schema = 'messaging' ORDER BY 1", Ct))
                .ShouldBe(["inbox", "known_queues", "outbox"]);
        }

        // Fails when a new version of Brighter changes its table: the script then needs the same change
        [Fact]
        public async Task Script_Outbox_IsTheOneOfBrighter()
        {
            var script = Normalize(await File.ReadAllTextAsync("messaging-postgresql.sql", Ct));

            script.ShouldContain(Normalize(PostgreSqlOutboxBuilder.GetDDL("outbox", schemaName: "messaging")));
        }

        // A Worker refuses before it reaches the broker, which does not exist here
        private IEnumerable<IHost> Hosts(HostSetup setup)
        {
            yield return MessagingHost.Api(_environment.Database, setup).Host;
            yield return MessagingHost.Worker(_environment.Database, "amqp://localhost:1", setup).Host;
            yield return MessagingHost.InMemory(_environment.Database, setup).Host;
        }

        private static string Normalize(string sql)
        {
            return string.Join(' ', sql.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
