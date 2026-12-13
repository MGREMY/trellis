using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Caching.FusionCache.Tests.TestInfrastructure;

namespace MGremy.Platform.Caching.FusionCache.Tests;

public sealed partial class FusionCacheServiceTests
{
    /// <summary>The caches of two modules on one instance, in memory: what goes through Redis is tested with Redis.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit : IDisposable
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly CacheHost _host = CacheHost.Start();

        public void Dispose()
        {
            _host.Dispose();
        }

        [Fact]
        public async Task TryGetAsync_MissingKey_IsAMiss()
        {
            var result = await _host.Alpha.TryGetAsync<string>("missing", Ct);

            result.HasValue.ShouldBeFalse();
        }

        [Fact]
        public async Task TryGetAsync_StoredValue_IsAHit()
        {
            await _host.Alpha.SetAsync("key", "value", ct: Ct);

            var result = await _host.Alpha.TryGetAsync<string>("key", Ct);

            result.ShouldBe(new CacheResult<string>(true, "value"));
        }

        [Fact]
        public async Task TryGetAsync_StoredNull_IsAHitWithoutValue()
        {
            await _host.Alpha.SetAsync<string?>("key", null, ct: Ct);

            var result = await _host.Alpha.TryGetAsync<string?>("key", Ct);

            result.HasValue.ShouldBeTrue();
            result.Value.ShouldBeNull();
        }

        [Fact]
        public async Task GetOrSetAsync_MissingKey_RunsTheFactoryOnceAndStoresTheResult()
        {
            var calls = 0;

            var first = await _host.Alpha.GetOrSetAsync("key", _ => { calls++; return ValueTask.FromResult(42); }, ct: Ct);
            var second = await _host.Alpha.GetOrSetAsync("key", _ => { calls++; return ValueTask.FromResult(43); }, ct: Ct);

            first.ShouldBe(42);
            second.ShouldBe(42);
            calls.ShouldBe(1);
        }

        [Fact]
        public async Task GetOrSetAsync_ConcurrentCalls_RunTheFactoryOnce()
        {
            var calls = 0;

            var values = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _host.Alpha.GetOrSetAsync("key", async _ =>
            {
                Interlocked.Increment(ref calls);
                await Task.Delay(100, Ct);
                return "value";
            }, ct: Ct).AsTask()));

            calls.ShouldBe(1);
            values.ShouldAllBe(x => x == "value");
        }

        [Fact]
        public async Task SetAsync_TwoModulesWithTheSameKey_DoNotCollide()
        {
            await _host.Alpha.SetAsync("key", "alpha", ct: Ct);
            await _host.Beta.SetAsync("key", "beta", ct: Ct);

            (await _host.Alpha.TryGetAsync<string>("key", Ct)).Value.ShouldBe("alpha");
            (await _host.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }

        [Fact]
        public async Task RemoveAsync_KeyOfAModule_LeavesTheSameKeyOfAnotherModule()
        {
            await _host.Alpha.SetAsync("key", "alpha", ct: Ct);
            await _host.Beta.SetAsync("key", "beta", ct: Ct);

            await _host.Alpha.RemoveAsync("key", Ct);

            (await _host.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeFalse();
            (await _host.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }

        [Fact]
        public async Task RemoveAsync_MissingKey_DoesNothing()
        {
            await Should.NotThrowAsync(() => _host.Alpha.RemoveAsync("missing", Ct).AsTask());
        }

        [Fact]
        public async Task RemoveByTagAsync_Tag_RemovesTheTaggedEntriesOnly()
        {
            await _host.Alpha.SetAsync("tagged-1", 1, ["group"], Ct);
            await _host.Alpha.SetAsync("tagged-2", 2, ["group", "other"], Ct);
            await _host.Alpha.SetAsync("untagged", 3, ct: Ct);
            await _host.Alpha.SetAsync("other-tag", 4, ["other-group"], Ct);

            await _host.Alpha.RemoveByTagAsync("group", Ct);

            (await _host.Alpha.TryGetAsync<int>("tagged-1", Ct)).HasValue.ShouldBeFalse();
            (await _host.Alpha.TryGetAsync<int>("tagged-2", Ct)).HasValue.ShouldBeFalse();
            (await _host.Alpha.TryGetAsync<int>("untagged", Ct)).Value.ShouldBe(3);
            (await _host.Alpha.TryGetAsync<int>("other-tag", Ct)).Value.ShouldBe(4);
        }

        [Fact]
        public async Task RemoveByTagAsync_TagOfAModule_LeavesTheSameTagOfAnotherModule()
        {
            await _host.Alpha.SetAsync("key", "alpha", ["group"], Ct);
            await _host.Beta.SetAsync("key", "beta", ["group"], Ct);

            await _host.Alpha.RemoveByTagAsync("group", Ct);

            (await _host.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeFalse();
            (await _host.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }

        [Fact]
        public async Task Clear_Module_RemovesItsEntriesAndNotTheOnesOfAnotherModule()
        {
            await _host.Alpha.SetAsync("key", "alpha", ct: Ct);
            await _host.Beta.SetAsync("key", "beta", ct: Ct);

            await _host.Alpha.Clear(Ct);

            (await _host.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeFalse();
            (await _host.Beta.TryGetAsync<string>("key", Ct)).Value.ShouldBe("beta");
        }
    }
}
