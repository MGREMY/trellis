using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Caching.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Caching.Tests;

public sealed partial class CachingServiceCollectionExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void AddRedisCaching_BlankConnectionString_Throws(string connectionString)
        {
            Should.Throw<ArgumentException>(() => new ServiceCollection().AddRedisCaching(connectionString));
        }

        [Fact]
        public void AddModuleCache_OutsideAModule_Throws()
        {
            Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddModuleCache());
        }

        [Fact]
        public void AddModuleCache_ModulesThatAskForOne_EachHaveTheirOwnCache()
        {
            using var host = CacheHost.Start("localhost:1");

            host.Alpha.ShouldNotBeSameAs(host.Beta);
        }

        [Fact]
        public void AddModuleCache_ModuleThatDoesNotAskForOne_HasNone()
        {
            using var host = CacheHost.Start("localhost:1");

            host.Services.GetKeyedService<ICacheService>(PlainModule.Id).ShouldBeNull();
        }

        [Fact]
        public void AddModuleCache_Resolved_IsTheSameInstanceEachTime()
        {
            using var host = CacheHost.Start("localhost:1");

            host.Services.GetRequiredKeyedService<ICacheService>(AlphaModule.Id).ShouldBeSameAs(host.Alpha);
        }
    }
}
