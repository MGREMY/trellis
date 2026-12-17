using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class ModuleStateTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void GetStatus_UnknownModule_IsDisabled()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>(_ => { }), TestHost.Enabled("Modules:Alpha"));

            var state = host.Services.GetRequiredService<IModuleState>();
            state.GetStatus("unknown").ShouldBe(ModuleStatus.Disabled);
            state.IsActive("unknown").ShouldBeFalse();
        }
    }
}
