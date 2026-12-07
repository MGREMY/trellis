using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Platform.Messaging.Brighter.Worker;
using MGremy.Tests.Shared.Containers;

namespace MGremy.Platform.Messaging.Brighter.Tests.Worker;

public sealed partial class SweeperLockTests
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
        public async Task ObtainLockAsync_HeldByAnotherWorker_IsRefusedUntilReleased()
        {
            var (first, second) = (new SweeperLock(_environment.Database), new SweeperLock(_environment.Database));

            var id = await first.ObtainLockAsync("sweep", Ct);

            id.ShouldNotBeNull();
            (await second.ObtainLockAsync("sweep", Ct)).ShouldBeNull();
            (await second.ObtainLockAsync("archive", Ct)).ShouldNotBeNull();

            await first.ReleaseLockAsync("sweep", id, Ct);
            (await second.ObtainLockAsync("sweep", Ct)).ShouldNotBeNull();
        }

        [Fact]
        public async Task ObtainLockAsync_HolderDies_IsFree()
        {
            var (first, second) = (new SweeperLock(_environment.Database), new SweeperLock(_environment.Database));
            await first.ObtainLockAsync("sweep", Ct);

            await _environment.ExecuteAsync(
                "SELECT pg_terminate_backend(pid) FROM pg_locks WHERE locktype = 'advisory' AND pid <> pg_backend_pid()", Ct);

            await Eventually.TrueAsync(async () => await second.ObtainLockAsync("sweep", Ct) is not null, Ct);
        }

        [Fact]
        public async Task ObtainLockAsync_RefusedManyTimes_KeepsNoConnection()
        {
            var (first, second) = (new SweeperLock(_environment.Database), new SweeperLock(_environment.Database));
            await first.ObtainLockAsync("sweep", Ct);

            for (var i = 0; i < 20; i++)
                (await second.ObtainLockAsync("sweep", Ct)).ShouldBeNull();

            (await _environment.CountAsync("pg_stat_activity WHERE datname = current_database()", Ct)).ShouldBeLessThan(5);
        }
    }
}
