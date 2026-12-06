using MGremy.Platform.Modules;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class ModuleServiceCollectionExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void AddModuleOwnership_ActiveModule_RecordsTheModuleAsOwner()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((s, _) => s.AddModuleOwnership<Owned>()),
                TestHost.Enabled("Modules:Alpha"));

            host.Services.GetServices<ModuleOwnership>().ShouldHaveSingleItem().ShouldBe(new ModuleOwnership("alpha", typeof(Owned)));
        }

        [Fact]
        public void AddModuleOwnership_OutsideAModule_Throws()
        {
            Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddModuleOwnership<Owned>());
        }

        [Fact]
        public void AddModuleOwnership_AfterTheModulesAreRegistered_Throws()
        {
            var builder = TestHost.CreateBuilder(TestHost.Enabled("Modules:Alpha"));
            builder.AddModules(m => m.Module<AlphaDefinition>((_, _) => { }));

            Should.Throw<InvalidOperationException>(() => builder.Services.AddModuleOwnership<Owned>());
        }

        private sealed class Owned;
    }
}
