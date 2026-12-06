using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.TestModules.Samples;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class ModuleStateTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void IsActiveOfType_TypeOfTheContracts_FollowsTheModule(bool enabled)
        {
            using var host = Build(enabled);

            host.Services.GetRequiredService<IModuleState>().IsActive<SampleMessage>().ShouldBe(enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void IsActiveOfType_TypeOfTheAbstractions_FollowsTheModule(bool enabled)
        {
            using var host = Build(enabled);

            host.Services.GetRequiredService<IModuleState>().IsActive<ISampleService>().ShouldBe(enabled);
        }

        [Fact]
        public void IsActiveOfType_RemoteModule_IsActive()
        {
            using var host = TestHost.Build(m => m.Remote<SamplesModuleDefinition>(_ => { }), TestHost.Enabled("Modules:Samples"));

            host.Services.GetRequiredService<IModuleState>().IsActive<ISampleService>().ShouldBeTrue();
        }

        [Fact]
        public void IsActiveOfType_TypeOfNoModule_Throws()
        {
            using var host = Build(enabled: true);

            Should.Throw<InvalidOperationException>(() => host.Services.GetRequiredService<IModuleState>().IsActive<string>());
        }

        [Fact]
        public void GetStatus_UnknownModule_IsDisabled()
        {
            using var host = Build(enabled: true);

            var state = host.Services.GetRequiredService<IModuleState>();
            state.GetStatus("unknown").ShouldBe(ModuleStatus.Disabled);
            state.IsActive("unknown").ShouldBeFalse();
        }

        private static IHost Build(bool enabled)
        {
            return TestHost.Build(
                m => m.Module<SamplesModuleDefinition>((_, _) => { }),
                enabled ? TestHost.Enabled("Modules:Samples") : null);
        }
    }
}
