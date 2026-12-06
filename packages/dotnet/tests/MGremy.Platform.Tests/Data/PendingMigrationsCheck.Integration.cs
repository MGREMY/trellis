using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using MGremy.Platform.Tests.Data.Migrations;
using MGremy.Platform.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Tests.Data;

public sealed partial class PendingMigrationsCheckTests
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
        }

        public ValueTask DisposeAsync()
        {
            return _database.DisposeAsync();
        }

        [Fact]
        public async Task Start_PendingMigrations_RefusesAndListsThem()
        {
            using var host = BuildHost();

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.Count.ShouldBe(2);
            exception.Problems.ShouldContain(x => x.Contains("20260101000000_CreateItems") && x.Contains(nameof(MigrationsContext)));
            exception.Problems.ShouldContain(x => x.Contains("20260102000000_AddItemsIndex"));
        }

        [Fact]
        public async Task Start_OnlyTheLastMigrationPending_ListsOnlyIt()
        {
            await using (var db = CreateContext())
                await db.Database.GetService<IMigrator>().MigrateAsync("20260101000000_CreateItems", Ct);
            using var host = BuildHost();

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.ShouldHaveSingleItem().ShouldContain("20260102000000_AddItemsIndex");
        }

        [Fact]
        public async Task Start_DatabaseUpToDate_Starts()
        {
            await using (var db = CreateContext())
                await db.Database.MigrateAsync(Ct);
            using var host = BuildHost();

            await host.StartAsync(Ct);
            await host.StopAsync(Ct);
        }

        [Fact]
        public async Task Start_PendingMigrations_StartsNoOtherHostedService()
        {
            var service = new RecordingHostedService();
            using var host = BuildHost(service);

            await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            service.Started.ShouldBeFalse();
        }

        [Fact]
        public void Build_PendingMigrations_DoesNotCheckTheDatabase()
        {
            // The EF Core tools build the host without starting it: they must work on a database that is behind
            using var host = BuildHost();

            host.Services.GetRequiredService<IModuleState>().ShouldNotBeNull();
        }

        private IHost BuildHost(IHostedService? other = null)
        {
            var builder = TestHost.CreateBuilder();
            if (other is not null)
                builder.Services.AddSingleton(other);

            builder.AddModules(m => m.Module<AlphaDefinition>((_, _) => { }));
            builder.Services.AddDbContext<MigrationsContext>(options => options
                .UseNpgsql(_database.ConnectionString)
                // The test migrations have no model snapshot
                .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

            return builder.Build();
        }

        private MigrationsContext CreateContext()
        {
            return new MigrationsContext(new DbContextOptionsBuilder<MigrationsContext>()
                .UseNpgsql(_database.ConnectionString)
                .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
                .Options);
        }

        private sealed class RecordingHostedService : IHostedService
        {
            public bool Started { get; private set; }

            public Task StartAsync(CancellationToken cancellationToken)
            {
                Started = true;

                return Task.CompletedTask;
            }

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
    }
}
