using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Caching.FusionCache.Extensions;
using MGremy.Platform.Caching.FusionCache.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Caching.FusionCache.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task StartAsync_DurationNotPositive_Refuses(int seconds)
        {
            using var host = CacheHost.Start(o => o.Duration = TimeSpan.FromSeconds(seconds));

            var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.Application.StartAsync(Ct));

            exception.Message.ShouldContain("Duration");
        }

        [Fact]
        public async Task SetAsync_ShorterDuration_ExpiresAfterIt()
        {
            using var host = CacheHost.Start(o => o.Duration = TimeSpan.FromMilliseconds(200));
            await host.Alpha.SetAsync("key", "value", ct: Ct);

            await Task.Delay(500, Ct);

            (await host.Alpha.TryGetAsync<string>("key", Ct)).HasValue.ShouldBeFalse();
        }

        [Fact]
        public async Task SetAsync_SessionCacheOfAspNetCore_IsNotUsedAsADistributedCache()
        {
            // ASP.NET Core registers it for its sessions: shared by the two caches, it would mix their entries
            var services = new ServiceCollection().AddDistributedMemoryCache().AddLogging();
            services.AddCaching(c => c.UseFusionCache());
            await using var provider = services.BuildServiceProvider();
            var engine = provider.GetRequiredService<ICacheEngine>();
            using var first = (IDisposable)engine.Create(AlphaDefinition.ModuleId);
            using var second = (IDisposable)engine.Create(AlphaDefinition.ModuleId);

            await ((ICacheService)first).SetAsync("key", "value", ct: Ct);

            (await ((ICacheService)second).TryGetAsync<string>("key", Ct)).HasValue.ShouldBeFalse();
        }
    }
}
