using MGremy.Platform.Caching.FusionCache.Redis.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using System.Text.RegularExpressions;
using StackExchange.Redis;

namespace MGremy.Platform.Caching.FusionCache.Redis.Tests;

public sealed partial class FusionCacheServiceTests
{
    /// <summary>
    /// Two modules, each on its cache, and two instances of the application on the same Redis: what goes through Redis.
    /// The behaviour of one instance is tested in memory, by the tests of MGremy.Platform.Caching.FusionCache.
    /// </summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(RedisCollection.Name)]
    public sealed partial class Integration(RedisFixture redis) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly List<CacheHost> _hosts = [];

        public async ValueTask InitializeAsync()
        {
            await redis.FlushAsync(Ct);
        }

        public ValueTask DisposeAsync()
        {
            foreach (var host in _hosts)
                host.Dispose();

            return ValueTask.CompletedTask;
        }

        [Fact]
        public async Task TryGetAsync_TupleStoredByAnotherInstance_KeepsItsElements()
        {
            await Start().Alpha.SetAsync("key", (Id: 42, Name: "value"), ct: Ct);

            var result = await Start().Alpha.TryGetAsync<(int Id, string Name)>("key", Ct);

            result.Value.ShouldBe((42, "value"));
        }

        [Fact]
        public async Task GetOrSetAsync_ValueStoredByAnotherInstance_ReadsItFromRedisWithoutTheFactory()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "from-first", ct: Ct);

            var value = await second.Alpha.GetOrSetAsync<string>("key", _ => throw new InvalidOperationException("The factory must not run."), ct: Ct);

            value.ShouldBe("from-first");
        }

        [Fact]
        public async Task SetAsync_TwoModulesWithTheSameKey_DoNotCollideInRedisEither()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "alpha", ct: Ct);
            await first.Beta.SetAsync("key", "beta", ct: Ct);

            // Another instance has nothing in memory: what it reads comes from Redis
            (await second.Alpha.TryGetAsync<string>("key", Ct)).Value.ShouldBe("alpha");
            (await second.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }

        [Fact]
        public async Task SetAsync_AnyKeyOrTag_IsPrefixedWithTheIdOfTheModuleInRedis()
        {
            var host = Start();
            await host.Alpha.SetAsync("key", "alpha", ["tag"], Ct);
            await host.Beta.SetAsync("key", "beta", ["tag"], Ct);
            await host.Alpha.RemoveByTagAsync("tag", Ct);

            var keys = await RedisKeysAsync();

            keys.ShouldNotBeEmpty();
            keys.ShouldAllBe(x => x.StartsWith("alpha:") || x.StartsWith("beta:"));
            keys.ShouldContain(x => x.StartsWith("alpha:") && x.Contains("tag"));
            keys.ShouldContain("beta:key");
        }

        [Fact]
        public async Task RemoveAsync_Key_RemovesItInTheOtherInstanceToo()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "value", ct: Ct);
            (await second.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeTrue();

            await first.Alpha.RemoveAsync("key", Ct);

            await Eventually.ShouldBeTrueAsync(async () => !(await second.Alpha.TryGetAsync<string>("key", Ct)).HasValue, Ct);
        }

        [Fact]
        public async Task SetAsync_ExistingKey_ReplacesTheValueInTheOtherInstanceToo()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "old", ct: Ct);
            (await second.Alpha.TryGetAsync<string>("key", Ct)).Value.ShouldBe("old");

            await first.Alpha.SetAsync("key", "new", ct: Ct);

            await Eventually.ShouldBeTrueAsync(async () => (await second.Alpha.TryGetAsync<string>("key", Ct)).Value == "new", Ct);
        }

        [Fact]
        public async Task RemoveByTagAsync_TagSeenByASecondInstance_RemovesTheEntriesFromItsMemoryToo()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "value", ["group"], Ct);
            // Read once: the entry is now in the memory of the second instance
            (await second.Alpha.TryGetAsync<string>("key", Ct)).Value.ShouldBe("value");

            await first.Alpha.RemoveByTagAsync("group", Ct);

            await Eventually.ShouldBeTrueAsync(async () => !(await second.Alpha.TryGetAsync<string>("key", Ct)).HasValue, Ct);
        }

        [Fact]
        public async Task RemoveByTagAsync_TagOfAModule_LeavesTheSameTagOfAnotherModule()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "alpha", ["group"], Ct);
            await first.Beta.SetAsync("key", "beta", ["group"], Ct);
            (await second.Beta.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeTrue();

            await first.Alpha.RemoveByTagAsync("group", Ct);

            await Eventually.ShouldBeTrueAsync(async () => !(await second.Alpha.TryGetAsync<string>("key", Ct)).HasValue, Ct);
            (await first.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
            (await second.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }

        [Fact]
        public async Task Clear_Module_RemovesItsEntriesOnEveryInstanceAndNotTheOnesOfAnotherModule()
        {
            var first = Start();
            var second = Start();
            await first.Alpha.SetAsync("key", "alpha", ct: Ct);
            await first.Beta.SetAsync("key", "beta", ct: Ct);
            (await second.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeTrue();

            await first.Alpha.Clear(Ct);

            (await first.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeFalse();
            await Eventually.ShouldBeTrueAsync(async () => !(await second.Alpha.TryGetAsync<string>("key", Ct)).HasValue, Ct);
            (await first.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
            (await second.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }

        [Fact]
        public async Task SetAsync_WithoutDuration_ExpiresInRedisAfterFiveMinutes()
        {
            var host = Start();
            await host.Alpha.SetAsync("key", "value", ct: Ct);

            var ttl = await RedisTimeToLiveAsync("v2:alpha:key");

            ttl.ShouldNotBeNull();
            ttl.Value.ShouldBeInRange(TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));
        }

        [GeneratedRegex(@"^v\d+:")]
        private static partial Regex VersionPrefix();

        private CacheHost Start()
        {
            var host = CacheHost.Start(redis.ConnectionString);
            _hosts.Add(host);

            return host;
        }

        private async Task<string[]> RedisKeysAsync()
        {
            await using var connection = await ConnectionMultiplexer.ConnectAsync(redis.ConnectionString);

            return connection.GetServers()
                .SelectMany(x => x.Keys(pattern: "*"))
                // FusionCache puts the version of its storage format before the prefix: "v2:alpha:key"
                .Select(x => VersionPrefix().Replace((string)x!, ""))
                .ToArray();
        }

        private async Task<TimeSpan?> RedisTimeToLiveAsync(string key)
        {
            await using var connection = await ConnectionMultiplexer.ConnectAsync(redis.ConnectionString);

            return await connection.GetDatabase().KeyTimeToLiveAsync(key);
        }
    }
}
