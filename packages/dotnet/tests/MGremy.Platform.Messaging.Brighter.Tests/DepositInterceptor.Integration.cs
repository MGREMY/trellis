using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Platform.TestModules.Samples;
using MGremy.Tests.Shared.Containers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace MGremy.Platform.Messaging.Brighter.Tests;

public sealed partial class DepositInterceptorTests
{
    /// <summary>An API and no Worker: what is in the outbox is what would be sent.</summary>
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
        public async Task SaveChangesAsync_DataAndMessage_SavesBoth()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.RunAsync(async (db, bus) =>
            {
                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);
                (await _environment.StateAsync(Ct)).ShouldBe((0, 0));

                (await db.SaveChangesAsync(Ct)).ShouldBe(1);

                db.Database.CurrentTransaction.ShouldBeNull();
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 1));
        }

        [Fact]
        public async Task SaveChangesAsync_MessageWithoutData_SavesIt()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.PublishAsync(Ct, Guid.NewGuid());

            (await _environment.StateAsync(Ct)).ShouldBe((0, 1));
        }

        [Fact]
        public async Task SaveChangesAsync_SeveralTimes_SavesEachMessageOnce()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.RunAsync(async (db, bus) =>
            {
                await bus.PublishAsync(Message(), Ct);
                await db.SaveChangesAsync(Ct);
                await db.SaveChangesAsync(Ct);
                (await _environment.StateAsync(Ct)).ShouldBe((0, 1));

                await bus.PublishAsync(Message(), Ct);
                await db.SaveChangesAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((0, 2));
        }

        [Fact]
        public async Task SaveChangesAsync_MoreMessagesThanOneCommandAccepts_SavesThemAll()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.PublishAsync(Ct, Enumerable.Range(0, 4000).Select(_ => Guid.NewGuid()).ToArray());

            (await _environment.StateAsync(Ct)).ShouldBe((0, 4000));
        }

        [Fact]
        public async Task SaveChangesAsync_NeverCalled_SendsNothingAndLeavesNoTransaction()
        {
            var api = await _environment.StartApiAsync(Ct);

            await Should.ThrowAsync<NotSupportedException>(() => api.RunAsync(async (db, bus) =>
            {
                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);
                db.Database.CurrentTransaction.ShouldBeNull();

                throw new NotSupportedException();
            }));

            (await _environment.StateAsync(Ct)).ShouldBe((0, 0));
        }

        [Fact]
        public async Task SaveChangesAsync_PooledContext_DoesNotSendWhatThePreviousScopeNeverSaved()
        {
            var api = await _environment.StartApiAsync(Ct, new HostSetup { PooledDbContext = true });
            DbContext? first = null;

            await api.RunAsync(async (db, bus) =>
            {
                first = db;
                await bus.PublishAsync(Message(), Ct);
            });
            await api.RunAsync(async (db, bus) =>
            {
                db.ShouldBeSameAs(first);
                db.Items.Add(new Item { Name = "a" });
                await db.SaveChangesAsync(Ct);
                (await _environment.StateAsync(Ct)).ShouldBe((1, 0));

                await bus.PublishAsync(Message(), Ct);
                await db.SaveChangesAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 1));
        }

        [Fact]
        public async Task SaveChangesAsync_Fails_RollsBackAndKeepsTheMessagesForTheNextOne()
        {
            var api = await _environment.StartApiAsync(Ct);
            await _environment.ExecuteAsync($"INSERT INTO items VALUES ('{Guid.NewGuid()}', 'taken', 0)", Ct);

            await api.RunAsync(async (db, bus) =>
            {
                var item = db.Items.Add(new Item { Name = "taken" }).Entity;
                await bus.PublishAsync(Message(), Ct);

                await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
                db.Database.CurrentTransaction.ShouldBeNull();
                (await _environment.StateAsync(Ct)).ShouldBe((1, 0));

                item.Name = "free";
                await db.SaveChangesAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((2, 1));
        }

        [Fact]
        public async Task SaveChangesAsync_ConcurrencyConflict_RollsBackAndKeepsTheMessages()
        {
            var api = await _environment.StartApiAsync(Ct);
            var id = Guid.NewGuid();
            await _environment.ExecuteAsync($"INSERT INTO items VALUES ('{id}', 'a', 7)", Ct);

            await api.RunAsync(async (db, bus) =>
            {
                var item = new Item { Id = id, Name = "a", Version = 1 };
                db.Attach(item);
                item.Name = "b";
                await bus.PublishAsync(Message(), Ct);

                await Should.ThrowAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync(Ct));
                db.Database.CurrentTransaction.ShouldBeNull();
                (await _environment.StateAsync(Ct)).ShouldBe((1, 0));

                await db.Entry(item).ReloadAsync(Ct);
                await db.SaveChangesAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 1));
        }

        [Fact]
        public async Task SaveChangesAsync_Cancelled_RollsBackAndKeepsTheMessages()
        {
            using var cancellation = new CancellationTokenSource();
            var slow = new BeforeInsert(() => cancellation.CancelAsync());
            var api = await _environment.StartApiAsync(Ct, new HostSetup { Database = x => x.AddInterceptors(slow) });

            await api.RunAsync(async (db, bus) =>
            {
                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);

                await Should.ThrowAsync<OperationCanceledException>(() => db.SaveChangesAsync(cancellation.Token));
                db.Database.CurrentTransaction.ShouldBeNull();
                (await _environment.StateAsync(Ct)).ShouldBe((0, 0));

                await db.SaveChangesAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 1));
        }

        [Fact]
        public async Task SaveChangesAsync_CommitFails_LeavesNoTransactionAndRefusesTheNextSave()
        {
            // The check is made by the commit, after every command succeeded
            await _environment.ExecuteAsync(
                """
                CREATE FUNCTION refuse() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'refused at commit'; END $$;
                CREATE CONSTRAINT TRIGGER refuse AFTER INSERT ON items DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION refuse();
                """,
                Ct);
            var api = await _environment.StartApiAsync(Ct);

            await api.RunAsync(async (db, bus) =>
            {
                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);

                (await Should.ThrowAsync<PostgresException>(() => db.SaveChangesAsync(Ct))).MessageText.ShouldBe("refused at commit");
                db.Database.CurrentTransaction.ShouldBeNull();

                // EF Core sees the item as saved: the message alone must not go
                (await Should.ThrowAsync<InvalidOperationException>(() => db.SaveChangesAsync(Ct))).Message.ShouldContain("new scope");
            });

            (await _environment.StateAsync(Ct)).ShouldBe((0, 0));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task SaveChangesAsync_TransactionOfTheApplication_FollowsItsOutcome(bool commit)
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.RunAsync(async (db, bus) =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(Ct);
                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);
                await db.SaveChangesAsync(Ct);
                await bus.PublishAsync(Message(), Ct);
                await db.SaveChangesAsync(Ct);

                db.Database.CurrentTransaction.ShouldBeSameAs(transaction);
                (await _environment.StateAsync(Ct)).ShouldBe((0, 0));
                if (commit) await transaction.CommitAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe(commit ? (1, 2) : (0, 0));
        }

        [Fact]
        public async Task SaveChangesAsync_FailsInATransactionCommittedAnyway_DoesNotSendTheMessage()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.RunAsync(async (db, bus) =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(Ct);
                db.Items.Add(new Item { Name = "a" });
                await db.SaveChangesAsync(Ct);

                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);
                await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));

                await transaction.CommitAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 0));
        }

        [Fact]
        public async Task SaveChangesAsync_AnotherInterceptorThrows_TheNextSaveStillCommits()
        {
            var throwing = new ThrowOnce();
            var api = await _environment.StartApiAsync(Ct, new HostSetup { LateDatabase = x => x.AddInterceptors(throwing) });

            await api.RunAsync(async (db, bus) =>
            {
                db.Items.Add(new Item { Name = "a" });
                await bus.PublishAsync(Message(), Ct);
                await Should.ThrowAsync<NotSupportedException>(() => db.SaveChangesAsync(Ct));

                await db.SaveChangesAsync(Ct);
                db.Database.CurrentTransaction.ShouldBeNull();
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 1));
        }

        [Fact]
        public async Task SaveChanges_WithMessages_ThrowsAndKeepsThem()
        {
            var api = await _environment.StartApiAsync(Ct);

            await api.RunAsync(async (db, bus) =>
            {
                db.Items.Add(new Item { Name = "a" });
                // ReSharper disable once MethodHasAsyncOverload
                db.SaveChanges().ShouldBe(1);

                await bus.PublishAsync(Message(), Ct);
                // ReSharper disable once MethodHasAsyncOverload
                Should.Throw<InvalidOperationException>(() => db.SaveChanges()).Message.ShouldContain("SaveChangesAsync");

                await db.SaveChangesAsync(Ct);
            });

            (await _environment.StateAsync(Ct)).ShouldBe((1, 1));
        }

        private static SampleMessage Message()
        {
            return new SampleMessage(Guid.NewGuid());
        }

        private sealed class BeforeInsert(Func<Task> action) : DbCommandInterceptor
        {
            private bool _done;

            public override async ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
                System.Data.Common.DbCommand command,
                CommandEventData eventData,
                InterceptionResult<System.Data.Common.DbDataReader> result,
                CancellationToken cancellationToken = default)
            {
                if (!_done && command.CommandText.Contains("INSERT INTO items"))
                {
                    _done = true;
                    await action();
                }

                return result;
            }
        }

        private sealed class ThrowOnce : SaveChangesInterceptor
        {
            private bool _done;

            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
                DbContextEventData eventData,
                InterceptionResult<int> result,
                CancellationToken cancellationToken = default)
            {
                if (_done) return ValueTask.FromResult(result);

                _done = true;
                throw new NotSupportedException();
            }
        }
    }
}
