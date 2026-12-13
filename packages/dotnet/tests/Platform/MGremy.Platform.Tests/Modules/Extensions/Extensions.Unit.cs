using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.TestModules.Samples;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Tests.Modules.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public void AddModules_CoreModuleDisabledByConfiguration_StaysActive()
        {
            using var host = TestHost.Build(
                m => m.Core<AlphaDefinition>(_ => { }),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = "false" });

            host.Services.GetRequiredService<IModuleState>().GetStatus("alpha").ShouldBe(ModuleStatus.Local);
        }

        [Fact]
        public void AddModules_ModuleWithoutConfiguration_IsDisabled()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>(_ => { }));

            var state = host.Services.GetRequiredService<IModuleState>();
            state.GetStatus("alpha").ShouldBe(ModuleStatus.Disabled);
            state.IsActive("alpha").ShouldBeFalse();
            state.ActiveModules.ShouldBeEmpty();
        }

        [Theory]
        [InlineData("false", ModuleStatus.Disabled)]
        [InlineData("true", ModuleStatus.Local)]
        [InlineData("TRUE", ModuleStatus.Local)]
        public void AddModules_ModuleWithEnabledSetting_FollowsIt(string enabled, ModuleStatus expected)
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>(_ => { }),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = enabled });

            host.Services.GetRequiredService<IModuleState>().GetStatus("alpha").ShouldBe(expected);
        }

        [Theory]
        [InlineData("true", ModuleStatus.Remote)]
        [InlineData("false", ModuleStatus.Disabled)]
        [InlineData(null, ModuleStatus.Disabled)]
        public void AddModules_RemoteModule_IsRemoteWhenEnabled(string? enabled, ModuleStatus expected)
        {
            using var host = TestHost.Build(
                m => m.Remote<AlphaDefinition>(_ => { }),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = enabled });

            var state = host.Services.GetRequiredService<IModuleState>();
            state.GetStatus("alpha").ShouldBe(expected);
            state.IsActive("alpha").ShouldBe(expected is ModuleStatus.Remote);
        }

        [Fact]
        public void AddModules_RemoteModule_RegistersItsClient()
        {
            using var host = TestHost.Build(
                m => m.Remote<AlphaDefinition>(s => s.AddSingleton(new RemoteClient())),
                TestHost.Enabled("Modules:Alpha"));

            host.Services.GetService<RemoteClient>().ShouldNotBeNull();
        }

        [Fact]
        public void AddModules_RemoteModuleWithSection_PassesItsSection()
        {
            string? path = null;

            using var host = TestHost.Build(
                m => m.Remote<AlphaDefinition>((_, section) => path = section.Path),
                TestHost.Enabled("Modules:Alpha"));

            path.ShouldBe("Modules:Alpha");
        }

        [Fact]
        public void AddModules_ActiveModules_ListsOnlyTheActiveOnesInDeclarationOrder()
        {
            using var host = TestHost.Build(
                m => m
                    .Module<GammaDefinition>(_ => { })
                    .Module<BetaDefinition>(_ => { })
                    .Module<AlphaDefinition>(_ => { }),
                new Dictionary<string, string?>
                {
                    ["Modules:Alpha:Enabled"] = "true",
                    ["Modules:Gamma:Enabled"] = "true"
                });

            host.Services.GetRequiredService<IModuleState>().ActiveModules.Select(x => x.Id).ShouldBe(["gamma", "alpha"]);
        }

        [Fact]
        public void AddModules_DisabledModule_RunsNothingOfItsRegistration()
        {
            var ran = false;
            var builder = TestHost.CreateBuilder();

            builder.AddModules(m => m.Module<AlphaDefinition>(module =>
            {
                ran = true;
                module.Services.AddSingleton<DisabledMarker>();
            }));

            ran.ShouldBeFalse();
            builder.Services.ShouldNotContain(x => x.ServiceType == typeof(DisabledMarker));
        }

        [Fact]
        public void AddModules_ActiveModule_RunsItsRegistrationOnceWithItsId()
        {
            var ids = new List<string>();

            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>(module => ids.Add(module.ModuleId)),
                TestHost.Enabled("Modules:Alpha"));

            ids.ShouldBe(["alpha"]);
        }

        [Fact]
        public void AddModules_ProblemsReportedByModules_AreReportedTogether()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m
                    .Module<AlphaDefinition>(module => module.ReportProblem("first"))
                    .Module<BlogPostsDefinition>(module => module.ReportProblem("second")),
                TestHost.Enabled("Modules:Alpha", "Modules:BlogPosts")));

            exception.Problems.ShouldBe(["first", "second"]);
        }

        [Fact]
        public async Task AddModules_ScopeWithoutActor_IsAnonymous()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>(_ => { }));
            await using var scope = host.Services.CreateAsyncScope();

            var actor = await scope.ServiceProvider.GetRequiredService<ICurrentActor>().GetAsync(Ct);

            actor.Value.ShouldBeOfType<AnonymousActor>();
        }

        [Fact]
        public async Task AddModules_ActorSetInAScope_IsTheCurrentActorOfThatScopeOnly()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>(_ => { }));
            await using var first = host.Services.CreateAsyncScope();
            await using var second = host.Services.CreateAsyncScope();

            first.ServiceProvider.GetRequiredService<ActorContext>().Set(new SystemActor("job"));

            (await first.ServiceProvider.GetRequiredService<ICurrentActor>().GetAsync(Ct)).Value.ShouldBe(new SystemActor("job"));
            (await second.ServiceProvider.GetRequiredService<ICurrentActor>().GetAsync(Ct)).Value.ShouldBeOfType<AnonymousActor>();
        }

        [Fact]
        public void AddModules_DeclarationOrder_DoesNotMatter()
        {
            var settings = TestHost.Enabled("Modules:Alpha", "Modules:Beta");

            using var requiredLast = TestHost.Build(
                m => m.Module<BetaDefinition>(_ => { }).Module<AlphaDefinition>(_ => { }),
                settings);
            using var requiredFirst = TestHost.Build(
                m => m.Module<AlphaDefinition>(_ => { }).Module<BetaDefinition>(_ => { }),
                settings);

            requiredLast.Services.GetRequiredService<IModuleState>().IsActive("beta").ShouldBeTrue();
            requiredFirst.Services.GetRequiredService<IModuleState>().IsActive("beta").ShouldBeTrue();
        }

        [Fact]
        public void AddModules_Delegates_RunOnlyOnceEveryModuleIsDeclaredAndChecked()
        {
            var ran = false;

            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m
                    .Module<AlphaDefinition>(_ => ran = true)
                    .Module<UpperCaseIdDefinition>(_ => { }),
                TestHost.Enabled("Modules:Alpha")));

            exception.Problems.ShouldNotBeEmpty();
            ran.ShouldBeFalse();
        }

        [Fact]
        public void AddModules_EachModule_ReceivesOnlyItsOwnSection()
        {
            var sections = new Dictionary<string, Dictionary<string, string?>>();
            var settings = new Dictionary<string, string?>
            {
                ["Modules:Alpha:Enabled"] = "true",
                ["Modules:Alpha:PageSize"] = "20",
                ["Modules:BlogPosts:Enabled"] = "true",
                ["Modules:BlogPosts:Secret"] = "s3",
                ["Modules:Other:Enabled"] = "true"
            };

            using var host = TestHost.Build(
                m => m
                    .Module<AlphaDefinition>(module => sections["alpha"] = Read(module.Configuration))
                    .Module<BlogPostsDefinition>(module => sections["blog-posts"] = Read(module.Configuration)),
                settings);

            sections["alpha"].ShouldBe(new Dictionary<string, string?>
            {
                ["Modules:Alpha:Enabled"] = "true",
                ["Modules:Alpha:PageSize"] = "20"
            }, ignoreOrder: true);
            sections["blog-posts"].ShouldBe(new Dictionary<string, string?>
            {
                ["Modules:BlogPosts:Enabled"] = "true",
                ["Modules:BlogPosts:Secret"] = "s3"
            }, ignoreOrder: true);

            static Dictionary<string, string?> Read(IConfigurationSection section) =>
                section.AsEnumerable().Where(x => x.Value is not null).ToDictionary(x => x.Key, x => x.Value);
        }

        [Theory]
        [InlineData(typeof(UpperCaseIdDefinition), "The id 'Bad_Id'")]
        [InlineData(typeof(DigitFirstIdDefinition), "The id '1st'")]
        [InlineData(typeof(LineBreakIdDefinition), "is not valid")]
        public void AddModules_InvalidId_Refuses(Type definition, string expected)
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => Declare(m, definition)));

            exception.Problems.ShouldContain(x => x.Contains(expected));
        }

        [Fact]
        public void AddModules_DuplicateId_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<AlphaDefinition>(_ => { })
                .Module<AlphaTwinDefinition>(_ => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'Modules:Alpha'");
        }

        [Fact]
        public void AddModules_IdsSharingASection_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<BlogPostsDefinition>(_ => { })
                .Module<BlogpostsDefinition>(_ => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("blog-posts", "blogposts");
        }

        [Theory]
        [InlineData(typeof(ModulesIdDefinition), "'modules'")]
        [InlineData(typeof(HealthIdDefinition), "'health'")]
        public void AddModules_ReservedId_Refuses(Type definition, string expected)
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => Declare(m, definition)));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll(expected, "reserved");
        }

        [Fact]
        public void AddModules_UnknownRequiresOrOptional_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<RequiresGhostDefinition>(_ => { })));

            exception.Problems.Count.ShouldBe(2);
            exception.Problems.ShouldContain(x => x.Contains("'ghost'") && x.Contains("Requires"));
            exception.Problems.ShouldContain(x => x.Contains("'phantom'") && x.Contains("Optional"));
        }

        [Fact]
        public void AddModules_CoreModuleInRequires_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Core<CoreOneDefinition>(_ => { })
                .Module<RequiresCoreDefinition>(_ => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'core-one'", "core module");
        }

        [Fact]
        public void AddModules_CoreModuleInOptional_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Core<CoreOneDefinition>(_ => { })
                .Module<OptionalCoreDefinition>(_ => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'core-one'", "Optional");
        }

        [Fact]
        public void AddModules_ActiveModuleRequiringADisabledOne_RefusesAndSaysHowToFix()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>(_ => { }).Module<BetaDefinition>(_ => { }),
                TestHost.Enabled("Modules:Beta")));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'beta' requires 'alpha'", "Modules:Alpha:Enabled");
        }

        [Fact]
        public void AddModules_DisabledModuleRequiringADisabledOne_Starts()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(_ => { })
                .Module<BetaDefinition>(_ => { }));

            host.Services.GetRequiredService<IModuleState>().ActiveModules.ShouldBeEmpty();
        }

        [Fact]
        public void AddModules_OptionalModuleDisabled_Starts()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>(_ => { }).Module<GammaDefinition>(_ => { }),
                TestHost.Enabled("Modules:Gamma"));

            host.Services.GetRequiredService<IModuleState>().IsActive("gamma").ShouldBeTrue();
        }

        [Fact]
        public void AddModules_PermissionsWithoutThePrefixOfTheirModule_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<WrongPermissionsDefinition>(_ => { })));

            exception.Problems.Count.ShouldBe(3);
            exception.Problems.ShouldContain(x => x.Contains("'other:read'"));
            exception.Problems.ShouldContain(x => x.Contains("'perms:'"));
            exception.Problems.ShouldContain(x => x.Contains("'permsread'"));
            exception.Problems.ShouldNotContain(x => x.Contains("'perms:ok'"));
        }

        [Fact]
        public void AddModules_InvalidEnabled_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>(_ => { }),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = "maybe" }));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'Modules:Alpha:Enabled' is 'maybe'");
        }

        [Fact]
        public void AddModules_SeveralDefinitionProblems_AreReportedTogether()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m
                    .Module<UpperCaseIdDefinition>(_ => { })
                    .Module<ModulesIdDefinition>(_ => { })
                    .Module<RequiresGhostDefinition>(_ => { })
                    .Module<WrongPermissionsDefinition>(_ => { }),
                new Dictionary<string, string?> { ["Modules:Perms:Enabled"] = "maybe" }));

            exception.Problems.Count.ShouldBe(8);
            exception.Message.ShouldStartWith("The application cannot start:");
            foreach (var problem in exception.Problems)
                exception.Message.ShouldContain($"- {problem}");
        }

        [Fact]
        public void AddModules_CalledTwice_Refuses()
        {
            var builder = TestHost.CreateBuilder();
            builder.AddModules(m => m.Module<AlphaDefinition>(_ => { }));

            Should.Throw<InvalidOperationException>(() => builder.AddModules(m => m.Module<BetaDefinition>(_ => { })));
        }

        [Fact]
        public async Task AddModules_DisabledModule_NeverLoadsItsImplementationAssembly()
        {
            var assemblies = await SamplesHostProcess.LoadedAssembliesAsync(enabled: false, Ct);

            assemblies.ShouldNotContain("MGremy.Platform.TestModules.Samples.Services");
        }

        [Fact]
        public async Task AddModules_ActiveModule_LoadsItsImplementationAssembly()
        {
            // The control of the test above: the same host does load the assembly once the module is active
            var assemblies = await SamplesHostProcess.LoadedAssembliesAsync(enabled: true, Ct);

            assemblies.ShouldContain("MGremy.Platform.TestModules.Samples.Services");
        }

        private static void Declare(ModuleDeclarations modules, Type definition)
        {
            typeof(ModuleDeclarations)
                .GetMethod(nameof(ModuleDeclarations.Module))!
                .MakeGenericMethod(definition)
                .Invoke(modules, [new Action<IModuleBuilder>(_ => { })]);
        }

        private sealed class RemoteClient;

        private sealed class DisabledMarker;
    }
}
