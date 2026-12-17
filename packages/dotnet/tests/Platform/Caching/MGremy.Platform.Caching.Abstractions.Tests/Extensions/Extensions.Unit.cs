using MGremy.Platform.Caching.Abstractions.Extensions;
using MGremy.Platform.Caching.Abstractions.Tests.TestInfrastructure;
using MGremy.Platform.Modules.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Caching.Abstractions.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public void AddCaching_NoEngine_Throws()
        {
            Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddCaching(_ => { }));
        }

        [Fact]
        public void AddCaching_CalledTwice_Throws()
        {
            var services = new ServiceCollection().AddCaching(c => c.UseFake());

            Should.Throw<InvalidOperationException>(() => services.AddCaching(c => c.UseFake()));
        }

        [Fact]
        public void AddCache_ModulesThatAskForOne_EachHaveTheirOwnCache()
        {
            using var host = Build(withEngine: true);

            host.Services.GetRequiredKeyedService<ICacheService>(AlphaDefinition.ModuleId)
                .ShouldBe(new FakeCache(AlphaDefinition.ModuleId));
            host.Services.GetRequiredKeyedService<ICacheService>(BetaDefinition.ModuleId)
                .ShouldBe(new FakeCache(BetaDefinition.ModuleId));
        }

        [Fact]
        public void AddCache_ModuleThatDoesNotAskForOne_HasNone()
        {
            using var host = Build(withEngine: true);

            host.Services.GetKeyedService<ICacheService>(PlainDefinition.ModuleId).ShouldBeNull();
        }

        [Fact]
        public void AddCache_Resolved_IsTheSameInstanceEachTime()
        {
            using var host = Build(withEngine: true);
            using var scope = host.Services.CreateScope();

            scope.ServiceProvider.GetRequiredKeyedService<ICacheService>(AlphaDefinition.ModuleId)
                .ShouldBeSameAs(host.Services.GetRequiredKeyedService<ICacheService>(AlphaDefinition.ModuleId));
        }

        [Fact]
        public async Task StartAsync_ModulesWithACacheButNoEngine_RefusesWithEveryOne()
        {
            using var host = Build(withEngine: false);

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.ShouldHaveSingleItem().ShouldContain("'alpha', 'beta'");
        }

        [Fact]
        public async Task StartAsync_NoModuleWithACache_StartsWithoutEngine()
        {
            var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Modules:Plain:Enabled"] = "true" });
            builder.AddModules(m => m.Module<PlainDefinition>(_ => { }));
            using var host = builder.Build();

            await Should.NotThrowAsync(() => host.StartAsync(Ct));
            await host.StopAsync(Ct);
        }

        private static IHost Build(bool withEngine)
        {
            var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Modules:Alpha:Enabled"] = "true",
                ["Modules:Beta:Enabled"] = "true",
                ["Modules:Plain:Enabled"] = "true"
            });

            if (withEngine)
                builder.Services.AddCaching(c => c.UseFake());

            builder.AddModules(m => m
                .Module<AlphaDefinition>(module => module.AddCache())
                .Module<BetaDefinition>(module => module.AddCache())
                .Module<PlainDefinition>(_ => { }));

            return builder.Build();
        }
    }
}
