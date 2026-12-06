using MGremy.Platform.Abstractions.Errors;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Data;
using MGremy.Platform.Tests.Data.Versioning;
using MGremy.Platform.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Tests.Data;

public sealed partial class VersionedSaveExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(DatabaseCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private TestDatabase _database = null!;

        public async ValueTask InitializeAsync()
        {
            _database = await TestDatabase.CreateAsync(containers, Ct);

            await using var db = CreateContext();
            await db.Database.EnsureCreatedAsync(Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _database.DisposeAsync();
        }

        [Fact]
        public async Task SaveVersionedAsync_VersionReadByTheCaller_SavesAndChangesTheVersion()
        {
            var id = await SeedAsync("before");
            var read = await ReadAsync(id);

            await using var db = CreateContext();
            var counter = await db.Set<Counter>().SingleAsync(Ct);
            counter.Name = "after";
            var result = await db.SaveVersionedAsync(counter, read.Version, Ct);

            result.Value.ShouldBeOfType<ServiceSuccessResponse>();
            var saved = await ReadAsync(id);
            saved.Name.ShouldBe("after");
            saved.Version.ShouldNotBe(read.Version);
        }

        [Fact]
        public async Task SaveVersionedAsync_EntityModifiedSinceTheCallerReadIt_ReturnsAConflictAndSavesNothing()
        {
            var id = await SeedAsync("before");
            var read = await ReadAsync(id);
            await ModifyAsync(id, "by someone else");

            await using var db = CreateContext();
            var counter = await db.Set<Counter>().SingleAsync(Ct);
            counter.Name = "stale";
            var result = await db.SaveVersionedAsync(counter, read.Version, Ct);

            var error = result.Value.ShouldBeOfType<ServiceErrorResponse>().Value.ShouldBeOfType<ConflictError>();
            error.Code.ShouldBe(PlatformErrors.ConcurrencyConflict);
            (await ReadAsync(id)).Name.ShouldBe("by someone else");
        }

        [Fact]
        public async Task SaveVersionedAsync_EntityDeletedSinceTheCallerReadIt_ReturnsAConflict()
        {
            var id = await SeedAsync("before");
            var read = await ReadAsync(id);

            await using var db = CreateContext();
            var counter = await db.Set<Counter>().SingleAsync(Ct);
            await using (var other = CreateContext())
                await other.Set<Counter>().ExecuteDeleteAsync(Ct);
            counter.Name = "late";
            var result = await db.SaveVersionedAsync(counter, read.Version, Ct);

            result.Value.ShouldBeOfType<ServiceErrorResponse>().Value.ShouldBeOfType<ConflictError>();
        }

        private async Task<Guid> SeedAsync(string name)
        {
            await using var db = CreateContext();
            var counter = new Counter { Id = Guid.NewGuid(), Name = name };
            db.Add(counter);
            await db.SaveChangesAsync(Ct);

            return counter.Id;
        }

        private async Task ModifyAsync(Guid id, string name)
        {
            await using var db = CreateContext();
            var counter = await db.Set<Counter>().SingleAsync(x => x.Id == id, Ct);
            counter.Name = name;
            await db.SaveChangesAsync(Ct);
        }

        private async Task<Counter> ReadAsync(Guid id)
        {
            await using var db = CreateContext();

            return await db.Set<Counter>().AsNoTracking().SingleAsync(x => x.Id == id, Ct);
        }

        private VersionContext CreateContext()
        {
            return new VersionContext(new DbContextOptionsBuilder<VersionContext>().UseNpgsql(_database.ConnectionString).Options);
        }
    }
}
