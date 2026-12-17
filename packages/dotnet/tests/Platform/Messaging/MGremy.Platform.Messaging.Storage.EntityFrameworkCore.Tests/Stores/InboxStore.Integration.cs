using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using MGremy.Tests.Shared.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.Stores;

public sealed partial class InboxStoreTests
{
    /// <summary>
    /// Real PostgreSQL: every test has its database. A handling is what the processor runs in ExecuteAsync: the inbox
    /// row, then the work of the handler, here a note.
    /// </summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(DatabaseCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private const string Queue = "beta.on.alpha.alpha-message";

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
        public async Task ExecuteAsync_NewMessage_SavesTheWorkOfTheHandlerWithTheInboxRow()
        {
            var handled = await HandleAsync(Guid.NewGuid(), Queue);

            handled.ShouldBeTrue();
            (await CountAsync<Note>()).ShouldBe(1);
            (await CountAsync<InboxMessage>()).ShouldBe(1);
        }

        [Fact]
        public async Task TryAddAsync_MessageAlreadyHandledByTheQueue_IsFalse()
        {
            var id = Guid.NewGuid();
            await HandleAsync(id, Queue);

            var handled = await HandleAsync(id, Queue);

            handled.ShouldBeFalse();
            (await CountAsync<Note>()).ShouldBe(1);
        }

        [Fact]
        public async Task TryAddAsync_MessageHandledByAnotherQueue_IsTrue()
        {
            var id = Guid.NewGuid();
            await HandleAsync(id, Queue);

            (await HandleAsync(id, "gamma.on.alpha.alpha-message")).ShouldBeTrue();
        }

        [Fact]
        public async Task ExecuteAsync_HandlerFails_SavesNeitherItsWorkNorTheInboxRow()
        {
            var id = Guid.NewGuid();

            await Should.ThrowAsync<InvalidOperationException>(() => HandleAsync(id, Queue, fail: true));

            (await CountAsync<Note>()).ShouldBe(0);
            (await CountAsync<InboxMessage>()).ShouldBe(0);
            (await HandleAsync(id, Queue)).ShouldBeTrue();
        }

        [Fact]
        public async Task ExecuteAsync_ChangesOfTheScopeMadeBefore_AreNotSaved()
        {
            await using var scope = _services.Scope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Notes.Add(new Note { Id = Guid.NewGuid(), Title = "Before" });
            var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();

            await inbox.ExecuteAsync(async token => await inbox.TryAddAsync(Guid.NewGuid(), Queue, token), Ct);

            (await CountAsync<Note>()).ShouldBe(0);
            (await CountAsync<InboxMessage>()).ShouldBe(1);
        }

        [Fact]
        public async Task ExecuteAsync_RetryOnFailure_RunsInTheExecutionStrategy()
        {
            await _services.DisposeAsync();
            _services = await StorageServices.CreateAsync(_database, retryOnFailure: true);

            (await HandleAsync(Guid.NewGuid(), Queue)).ShouldBeTrue();

            (await CountAsync<Note>()).ShouldBe(1);
            (await CountAsync<InboxMessage>()).ShouldBe(1);
        }

        [Fact]
        public async Task ExecuteAsync_TwoWorkersHandlingTheSameMessageAtOnce_OnlyOneCommits()
        {
            var id = Guid.NewGuid();
            // Both are past TryAddAsync before either saves: only the key can stop the second one
            var bothChecked = new Barrier(2);

            var results = await Task.WhenAll(
                Task.Run(() => TryHandleAsync(id, bothChecked), Ct),
                Task.Run(() => TryHandleAsync(id, bothChecked), Ct));

            results.Count(x => x).ShouldBe(1);
            (await CountAsync<Note>()).ShouldBe(1);
            (await CountAsync<InboxMessage>()).ShouldBe(1);
        }

        [Fact]
        public async Task CleanAsync_Date_DeletesOnlyTheRowsHandledBefore()
        {
            var now = DateTimeOffset.UtcNow;
            await using (var scope = _services.Scope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Set<InboxMessage>().AddRange(
                    new InboxMessage { MessageId = Guid.NewGuid(), Queue = Queue, HandledAt = now.AddDays(-31) },
                    new InboxMessage { MessageId = Guid.NewGuid(), Queue = Queue, HandledAt = now.AddDays(-1) });
                await db.SaveChangesAsync(Ct);
            }

            await using (var scope = _services.Scope())
                await scope.ServiceProvider.GetRequiredService<IInboxStore>().CleanAsync(now.AddDays(-30), Ct);

            await using (var scope = _services.Scope())
            {
                var rows = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<InboxMessage>().ToListAsync(Ct);
                rows.ShouldHaveSingleItem().HandledAt.ShouldBeGreaterThan(now.AddDays(-30));
            }
        }

        /// <summary>Handles a message in a scope of its own; whether the handler ran.</summary>
        private async Task<bool> HandleAsync(Guid id, string queue, bool fail = false)
        {
            await using var scope = _services.Scope();
            var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var handled = false;

            await inbox.ExecuteAsync(
                async token =>
                {
                    if (!await inbox.TryAddAsync(id, queue, token))
                        return;

                    db.Notes.Add(new Note { Id = Guid.NewGuid(), Title = "Handled" });
                    handled = true;

                    if (fail)
                        throw new InvalidOperationException("The handler failed.");
                },
                Ct);

            return handled;
        }

        /// <summary>Handles the message once both Workers have checked the inbox; whether this one committed.</summary>
        private async Task<bool> TryHandleAsync(Guid id, Barrier bothChecked)
        {
            await using var scope = _services.Scope();
            var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            try
            {
                await inbox.ExecuteAsync(
                    async token =>
                    {
                        (await inbox.TryAddAsync(id, Queue, token)).ShouldBeTrue();
                        db.Notes.Add(new Note { Id = Guid.NewGuid(), Title = "Handled" });
                        bothChecked.SignalAndWait(TimeSpan.FromSeconds(10), token).ShouldBeTrue();
                    },
                    Ct);

                return true;
            }
            catch (DbUpdateException)
            {
                return false;
            }
        }

        private async Task<int> CountAsync<T>()
            where T : class
        {
            await using var scope = _services.Scope();

            return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<T>().CountAsync(Ct);
        }
    }
}
