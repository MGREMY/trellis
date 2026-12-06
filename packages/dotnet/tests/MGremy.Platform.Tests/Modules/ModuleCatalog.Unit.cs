using MGremy.Platform.Modules;
using MGremy.Platform.TestModules.Samples;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class ModuleCatalogTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void GetModuleId_TypeOfTheContracts_ReturnsTheModule()
        {
            using var host = TestHost.Build(m => m.Module<SamplesModuleDefinition>((_, _) => { }));

            host.Services.GetRequiredService<ModuleCatalog>().GetModuleId(typeof(SampleMessage)).ShouldBe("samples");
        }

        [Fact]
        public void GetModuleId_TypeOfTheAbstractions_ReturnsTheModule()
        {
            using var host = TestHost.Build(m => m.Module<SamplesModuleDefinition>((_, _) => { }));

            host.Services.GetRequiredService<ModuleCatalog>().GetModuleId(typeof(ISampleService)).ShouldBe("samples");
        }

        [Fact]
        public void GetModuleId_TypeOfNoModule_Throws()
        {
            using var host = TestHost.Build(m => m.Module<SamplesModuleDefinition>((_, _) => { }));

            var exception = Should.Throw<InvalidOperationException>(
                () => host.Services.GetRequiredService<ModuleCatalog>().GetModuleId(typeof(string)));

            exception.Message.ShouldContain("belongs to no module");
        }

        [Fact]
        public void GetModuleId_AssemblyOfSeveralModules_Throws()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>((_, _) => { })
                .Module<BetaDefinition>((_, _) => { }));

            var exception = Should.Throw<InvalidOperationException>(
                () => host.Services.GetRequiredService<ModuleCatalog>().GetModuleId(typeof(AlphaMessage)));

            exception.Message.ShouldContain("alpha, beta");
        }

        [Fact]
        public void Modules_DisabledModuleIncluded_ListsEveryDeclaredModule()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>((_, _) => { })
                .Module<SamplesModuleDefinition>((_, _) => { }));

            host.Services.GetRequiredService<ModuleCatalog>().Modules.Select(x => x.Id).ShouldBe(["alpha", "samples"]);
        }
    }
}
