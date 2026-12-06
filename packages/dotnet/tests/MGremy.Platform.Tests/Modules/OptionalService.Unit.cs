using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.TestModules.Samples;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class OptionalServiceTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void TryGet_LocalModule_ReturnsItsService()
        {
            using var host = TestHost.Build(
                m => m.Module<SamplesModuleDefinition>((s, _) => s.AddScoped<ISampleService, StubSampleService>()),
                TestHost.Enabled("Modules:Samples"));
            using var scope = host.Services.CreateScope();

            var optional = scope.ServiceProvider.GetRequiredService<IOptionalService<ISampleService>>();

            optional.IsActive.ShouldBeTrue();
            optional.TryGet(out var service).ShouldBeTrue();
            service.ShouldBeOfType<StubSampleService>();
        }

        [Fact]
        public void TryGet_RemoteModule_ReturnsItsClient()
        {
            using var host = TestHost.Build(
                m => m.Remote<SamplesModuleDefinition>(s => s.AddScoped<ISampleService, StubSampleService>()),
                TestHost.Enabled("Modules:Samples"));
            using var scope = host.Services.CreateScope();

            var optional = scope.ServiceProvider.GetRequiredService<IOptionalService<ISampleService>>();

            optional.IsActive.ShouldBeTrue();
            optional.TryGet(out var service).ShouldBeTrue();
            service.ShouldBeOfType<StubSampleService>();
        }

        [Fact]
        public void TryGet_DisabledModule_ReturnsNothing()
        {
            using var host = TestHost.Build(
                m => m.Module<SamplesModuleDefinition>((s, _) => s.AddScoped<ISampleService, StubSampleService>()));
            using var scope = host.Services.CreateScope();

            var optional = scope.ServiceProvider.GetRequiredService<IOptionalService<ISampleService>>();

            optional.IsActive.ShouldBeFalse();
            optional.TryGet(out var service).ShouldBeFalse();
            service.ShouldBeNull();
        }

        [Fact]
        public void TryGet_ActiveModuleWithoutItsService_Throws()
        {
            using var host = TestHost.Build(
                m => m.Module<SamplesModuleDefinition>((_, _) => { }),
                TestHost.Enabled("Modules:Samples"));
            using var scope = host.Services.CreateScope();

            var optional = scope.ServiceProvider.GetRequiredService<IOptionalService<ISampleService>>();

            Should.Throw<InvalidOperationException>(() => optional.TryGet(out _));
        }

        private sealed class StubSampleService : ISampleService
        {
            public Task<Abstractions.Services.ServiceResponse<int>> ExecuteAsync(Guid query, CancellationToken ct = default) =>
                Task.FromResult<Abstractions.Services.ServiceResponse<int>>(0);
        }
    }
}
