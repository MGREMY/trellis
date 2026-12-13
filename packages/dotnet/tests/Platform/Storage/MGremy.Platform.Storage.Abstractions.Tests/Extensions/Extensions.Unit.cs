using MGremy.Platform.Storage.Abstractions.Extensions;
using MGremy.Platform.Storage.Abstractions.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Storage.Abstractions.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public void AddStorage_Default_IsInjectedDirectlyAndThroughTheFactory()
        {
            using var host = StorageHost.Build(s => s.UseFake(), m => m.Module<AlphaDefinition>(module => module.AddStorage()));

            var direct = host.Services.GetRequiredKeyedService<IFileStorageService>(AlphaDefinition.ModuleId);
            var created = host.Services.GetRequiredKeyedService<IFileStorageFactory>(AlphaDefinition.ModuleId).Create();

            direct.ShouldBe(new FakeFileStorageService(StorageConstants.DefaultName, AlphaDefinition.ModuleId));
            created.ShouldBe(direct);
        }

        [Fact]
        public void AddStorage_NamedStorage_IsOpenedForTheModuleThroughTheFactory()
        {
            using var host = StorageHost.Build(
                s => s.UseFake().Add("temp", t => t.UseFake()),
                m => m
                    .Module<AlphaDefinition>(module => module.AddStorage("temp"))
                    .Module<BetaDefinition>(module => module.AddStorage("temp")));

            host.Services.GetRequiredKeyedService<IFileStorageFactory>(AlphaDefinition.ModuleId).Create("temp")
                .ShouldBe(new FakeFileStorageService("temp", AlphaDefinition.ModuleId));
            host.Services.GetRequiredKeyedService<IFileStorageFactory>(BetaDefinition.ModuleId).Create("temp")
                .ShouldBe(new FakeFileStorageService("temp", BetaDefinition.ModuleId));
        }

        [Fact]
        public void AddStorage_OnlyANamedStorage_InjectsNoDefault()
        {
            using var host = StorageHost.Build(
                s => s.UseFake().Add("temp", t => t.UseFake()),
                m => m.Module<AlphaDefinition>(module => module.AddStorage("temp")));

            host.Services.GetKeyedService<IFileStorageService>(AlphaDefinition.ModuleId).ShouldBeNull();
        }

        [Fact]
        public void Create_StorageTheModuleDidNotDeclare_Throws()
        {
            using var host = StorageHost.Build(
                s => s.UseFake().Add("temp", t => t.UseFake()),
                m => m.Module<AlphaDefinition>(module => module.AddStorage()));

            var factory = host.Services.GetRequiredKeyedService<IFileStorageFactory>(AlphaDefinition.ModuleId);

            Should.Throw<InvalidOperationException>(() => factory.Create("temp")).Message.ShouldContain("'temp'");
        }

        [Fact]
        public async Task StartAsync_ModulesUsingAStorageTheHostDoesNotDefine_RefusesWithEveryOne()
        {
            using var host = StorageHost.Build(
                s => s.UseFake(),
                m => m
                    .Module<AlphaDefinition>(module => module.AddStorage("temp").AddStorage("archive"))
                    .Module<BetaDefinition>(module => module.AddStorage("temp")));

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.Count.ShouldBe(2);
            exception.Problems.ShouldContain(x => x.Contains("'alpha', 'beta'") && x.Contains("'temp'"));
            exception.Problems.ShouldContain(x => x.Contains("'alpha'") && x.Contains("'archive'"));
        }

        [Fact]
        public void AddStorage_CalledTwice_Throws()
        {
            var services = new ServiceCollection().AddStorage(s => s.UseFake());

            Should.Throw<InvalidOperationException>(() => services.AddStorage(s => s.UseFake()));
        }

        [Fact]
        public void AddStorage_NoEngine_Throws()
        {
            Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddStorage(_ => { }));
        }

        [Fact]
        public void AddStorage_StorageDefinedTwice_Throws()
        {
            var exception = Should.Throw<InvalidOperationException>(() => new ServiceCollection()
                .AddStorage(s => s.UseFake().Add("temp", t => t.UseFake()).Add("temp", t => t.UseFake())));

            exception.Message.ShouldContain("'temp'");
        }

        [Fact]
        public void AddStorage_TwoDefaultEngines_Throws()
        {
            var exception = Should.Throw<InvalidOperationException>(() => new ServiceCollection()
                .AddStorage(s => s.UseFake().UseFake()));

            exception.Message.ShouldContain("'default'");
        }

        [Fact]
        public void AddStorage_NamedStorageWithoutEngine_Throws()
        {
            var exception = Should.Throw<InvalidOperationException>(() => new ServiceCollection()
                .AddStorage(s => s.UseFake().Add("temp", _ => { })));

            exception.Message.ShouldContain("'temp'");
        }
    }
}
