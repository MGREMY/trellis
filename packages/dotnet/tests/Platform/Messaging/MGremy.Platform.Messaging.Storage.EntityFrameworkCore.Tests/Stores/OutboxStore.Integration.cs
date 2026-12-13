using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using MGremy.Tests.Shared.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.Stores;

public sealed partial class OutboxStoreTests
{
    /// <summary>Real PostgreSQL: every test has its database, with the tables of the application and of the messaging.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(DatabaseCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private static readonly TimeSpan Claim = TimeSpan.FromSeconds(30);

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private TestDatabase _database = null!;
        private StorageServices _services = null!;

        public async ValueTask InitializeAsync()
        {
            _database = await TestDatabase.CreateAsync(containers, Ct);
            _services = await StorageServices.CreateAsync(_database);
        }

        public async ValueTask DisposeAsync()
        {
            await _services.DisposeAsync();
            await _database.DisposeAsync();
        }

        [Fact]
        public async Task Add_SaveOfTheCaller_SavesTheMessageWithTheData()
        {
            await using (var scope = _services.Scope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Notes.Add(new Note { Id = Guid.NewGuid(), Title = "Hello" });
                scope.ServiceProvider.GetRequiredService<IOutboxStore>().Add(_services.Message());

                await db.SaveChangesAsync(Ct);
            }

            (await CountAsync<Note>()).ShouldBe(1);
            (await CountAsync<OutboxMessage>()).ShouldBe(1);
        }

        [Fact]
        public async Task Add_SaveNeverCalled_SavesNothing()
        {
            await using (var scope = _services.Scope())
                scope.ServiceProvider.GetRequiredService<IOutboxStore>().Add(_services.Message());

            (await CountAsync<OutboxMessage>()).ShouldBe(0);
        }

        [Fact]
        public async Task AddNowAsync_ChangesOfTheCallerNotSaved_SavesTheMessageAlone()
        {
            await using (var scope = _services.Scope())
            {
                scope.ServiceProvider.GetRequiredService<AppDbContext>().Notes.Add(new Note { Id = Guid.NewGuid() });

                await scope.ServiceProvider.GetRequiredService<IOutboxStore>().AddNowAsync(_services.Message(), Ct);
            }

            (await CountAsync<OutboxMessage>()).ShouldBe(1);
            (await CountAsync<Note>()).ShouldBe(0);
        }

        [Fact]
        public async Task ClaimAsync_Messages_GivesTheOldestFirstUpToTheBatch()
        {
            var messages = await SeedAsync(3);

            var claimed = await ClaimAsync(2);

            claimed.ShouldBe(messages.Take(2));
        }

        [Fact]
        public async Task ClaimAsync_MessagesAlreadyClaimed_AreNotClaimedAgainBeforeTheClaimEnds()
        {
            await SeedAsync(2);
            await ClaimAsync(10);

            _services.Time.Advance(Claim - TimeSpan.FromSeconds(1));

            (await ClaimAsync(10)).ShouldBeEmpty();
        }

        [Fact]
        public async Task ClaimAsync_ClaimEnded_ClaimsThemAgain()
        {
            var messages = await SeedAsync(2);
            await ClaimAsync(10);

            _services.Time.Advance(Claim + TimeSpan.FromSeconds(1));

            (await ClaimAsync(10)).ShouldBe(messages);
        }

        [Fact]
        public async Task ClaimAsync_TwoWorkersAtOnce_NeverGetTheSameMessage()
        {
            var messages = await SeedAsync(200);

            var claims = await Task.WhenAll(ClaimAllAsync(), ClaimAllAsync());

            var claimed = claims.SelectMany(x => x).Select(x => x.Id).ToList();
            claimed.Count.ShouldBe(200);
            claimed.ShouldBe(messages.Select(x => x.Id), ignoreOrder: true);
        }

        [Fact]
        public async Task CompleteAsync_Delete_RemovesTheGivenMessagesOnly()
        {
            var messages = await SeedAsync(3);
            await ClaimAsync(10);

            await CompleteAsync(messages[0].Id, messages[2].Id);

            (await Rows()).Select(x => x.Id).ShouldBe([messages[1].Id]);
        }

        [Fact]
        public async Task CompleteAsync_Keep_MarksThemSentAndNeverClaimsThemAgain()
        {
            await _services.DisposeAsync();
            _services = await StorageServices.CreateAsync(_database, o => o.OutboxCleanup = OutboxCleanup.Keep);
            var messages = await SeedAsync(2);
            await ClaimAsync(10);

            await CompleteAsync(messages[0].Id);
            _services.Time.Advance(Claim + TimeSpan.FromSeconds(1));

            (await Rows()).Single(x => x.Id == messages[0].Id).SentAt.ShouldNotBeNull();
            (await ClaimAsync(10)).ShouldBe([messages[1]]);
        }

        [Fact]
        public async Task ClaimAsync_CustomTables_UsesThemInTheirSchema()
        {
            // A database of its own: the schema of a database that already has tables is not created again
            await _services.DisposeAsync();
            await _database.DisposeAsync();
            _database = await TestDatabase.CreateAsync(containers, Ct);
            _services = await StorageServices.CreateAsync<CustomTablesDbContext>(_database);
            var messages = await SeedAsync(1);

            (await ClaimAsync(10)).ShouldBe(messages);
            (await _database.QueryAsync(
                    "SELECT table_schema || '.' || table_name FROM information_schema.tables " +
                    "WHERE table_schema = 'messaging' ORDER BY table_name",
                    Ct))
                .ShouldBe(["messaging.app_inbox", "messaging.app_outbox"]);
        }

        private async Task<List<OutgoingMessage>> SeedAsync(int count)
        {
            var messages = new List<OutgoingMessage>();
            await using var scope = _services.Scope();
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxStore>();

            for (var i = 0; i < count; i++)
            {
                // A tick apart: the claim orders them by their creation
                _services.Time.Advance(TimeSpan.FromMilliseconds(1));
                var message = _services.Message($"{i}");
                outbox.Add(message);
                messages.Add(message);
            }

            await _services.Db(scope).SaveChangesAsync(Ct);

            return messages;
        }

        private async Task<IReadOnlyList<OutgoingMessage>> ClaimAsync(int batchSize)
        {
            await using var scope = _services.Scope();

            return await scope.ServiceProvider.GetRequiredService<IOutboxStore>()
                .ClaimAsync(batchSize, _services.Time.GetUtcNow() + Claim, Ct);
        }

        private async Task<List<OutgoingMessage>> ClaimAllAsync()
        {
            var claimed = new List<OutgoingMessage>();

            while (await ClaimAsync(7) is [_, ..] batch)
                claimed.AddRange(batch);

            return claimed;
        }

        private async Task CompleteAsync(params Guid[] ids)
        {
            await using var scope = _services.Scope();

            await scope.ServiceProvider.GetRequiredService<IOutboxStore>().CompleteAsync(ids, Ct);
        }

        private async Task<List<OutboxMessage>> Rows()
        {
            await using var scope = _services.Scope();

            return await _services.Db(scope).Set<OutboxMessage>().AsNoTracking().ToListAsync(Ct);
        }

        private async Task<int> CountAsync<T>()
            where T : class
        {
            await using var scope = _services.Scope();

            return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<T>().CountAsync(Ct);
        }
    }
}
