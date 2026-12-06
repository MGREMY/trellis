using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging;
using MGremy.Platform.Modules;
using MGremy.Platform.TestModules.Samples;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class ModuleHostExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void AddModules_CoreModuleDisabledByConfiguration_StaysActive()
        {
            using var host = TestHost.Build(
                m => m.Core<AlphaDefinition>((_, _) => { }),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = "false" });

            host.Services.GetRequiredService<IModuleState>().GetStatus("alpha").ShouldBe(ModuleStatus.Local);
        }

        [Fact]
        public void AddModules_ModuleWithoutConfiguration_IsDisabled()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>((_, _) => { }));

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
                m => m.Module<AlphaDefinition>((_, _) => { }),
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
                    .Module<GammaDefinition>((_, _) => { })
                    .Module<BetaDefinition>((_, _) => { })
                    .Module<AlphaDefinition>((_, _) => { }),
                new Dictionary<string, string?>
                {
                    ["Modules:Alpha:Enabled"] = "true",
                    ["Modules:Gamma:Enabled"] = "true"
                });

            host.Services.GetRequiredService<IModuleState>().ActiveModules.Select(x => x.Id).ShouldBe(["gamma", "alpha"]);
        }

        [Fact]
        public void AddModules_DisabledModule_RunsNoneOfItsDelegates()
        {
            var calls = new List<string>();

            using var host = TestHost.Build(m => m.Module<AlphaDefinition>(
                (_, _) => calls.Add("services"),
                c => calls.Add("consumers")));

            calls.ShouldBeEmpty();
        }

        [Fact]
        public void AddModules_DisabledModule_RegistersNoServiceHandlerScheduleNorOwnership()
        {
            var builder = TestHost.CreateBuilder();
            builder.AddModules(m => m.Module<AlphaDefinition>(
                (s, _) => s.AddSingleton<DisabledMarker>().AddModuleOwnership<DisabledMarker>(),
                c => c
                    .Handle<AlphaMessage, AlphaMessageHandler>()
                    .Schedule<AlphaCommand>("0 3 * * *")));

            var services = builder.Services;
            services.ShouldNotContain(x => x.ServiceType == typeof(DisabledMarker));
            services.ShouldNotContain(x => x.ServiceType == typeof(AlphaMessageHandler));
            services.ShouldNotContain(x => x.ServiceType == typeof(ModuleOwnership));
            services.ShouldNotContain(x => x.ServiceType == typeof(MessageHandlerRegistration));
            services.ShouldNotContain(x => x.ServiceType == typeof(ScheduleRegistration));
        }

        [Fact]
        public void AddModules_ActiveModule_RunsItsDelegatesOnce()
        {
            var calls = new List<string>();

            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => calls.Add("services"), _ => calls.Add("consumers")),
                TestHost.Enabled("Modules:Alpha"));

            calls.ShouldBe(["services", "consumers"]);
        }

        [Fact]
        public void AddModules_DeclarationOrder_DoesNotMatter()
        {
            var settings = TestHost.Enabled("Modules:Alpha", "Modules:Beta");

            using var requiredLast = TestHost.Build(
                m => m.Module<BetaDefinition>((_, _) => { }).Module<AlphaDefinition>((_, _) => { }),
                settings);
            using var requiredFirst = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }).Module<BetaDefinition>((_, _) => { }),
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
                    .Module<AlphaDefinition>((_, _) => ran = true)
                    .Module<UpperCaseIdDefinition>((_, _) => { }),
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
                    .Module<AlphaDefinition>((_, section) => sections["alpha"] = Read(section))
                    .Module<BlogPostsDefinition>((_, section) => sections["blog-posts"] = Read(section)),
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
                .Module<AlphaDefinition>((_, _) => { })
                .Module<AlphaTwinDefinition>((_, _) => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'Modules:Alpha'");
        }

        [Fact]
        public void AddModules_IdsSharingASection_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<BlogPostsDefinition>((_, _) => { })
                .Module<BlogpostsDefinition>((_, _) => { })));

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
                .Module<RequiresGhostDefinition>((_, _) => { })));

            exception.Problems.Count.ShouldBe(2);
            exception.Problems.ShouldContain(x => x.Contains("'ghost'") && x.Contains("Requires"));
            exception.Problems.ShouldContain(x => x.Contains("'phantom'") && x.Contains("Optional"));
        }

        [Fact]
        public void AddModules_CoreModuleInRequires_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Core<CoreOneDefinition>((_, _) => { })
                .Module<RequiresCoreDefinition>((_, _) => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'core-one'", "core module");
        }

        [Fact]
        public void AddModules_CoreModuleInOptional_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Core<CoreOneDefinition>((_, _) => { })
                .Module<OptionalCoreDefinition>((_, _) => { })));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'core-one'", "Optional");
        }

        [Fact]
        public void AddModules_ActiveModuleRequiringADisabledOne_RefusesAndSaysHowToFix()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }).Module<BetaDefinition>((_, _) => { }),
                TestHost.Enabled("Modules:Beta")));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'beta' requires 'alpha'", "Modules:Alpha:Enabled");
        }

        [Fact]
        public void AddModules_DisabledModuleRequiringADisabledOne_Starts()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>((_, _) => { })
                .Module<BetaDefinition>((_, _) => { }));

            host.Services.GetRequiredService<IModuleState>().ActiveModules.ShouldBeEmpty();
        }

        [Fact]
        public void AddModules_OptionalModuleDisabled_Starts()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }).Module<GammaDefinition>((_, _) => { }),
                TestHost.Enabled("Modules:Gamma"));

            host.Services.GetRequiredService<IModuleState>().IsActive("gamma").ShouldBeTrue();
        }

        [Fact]
        public void AddModules_PermissionsWithoutThePrefixOfTheirModule_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<WrongPermissionsDefinition>((_, _) => { })));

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
                m => m.Module<AlphaDefinition>((_, _) => { }),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = "maybe" }));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'Modules:Alpha:Enabled' is 'maybe'");
        }

        [Fact]
        public void AddModules_ModulesOwningTheSameEntity_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m
                    .Module<AlphaDefinition>((s, _) => s.AddModuleOwnership<SharedEntity>())
                    .Module<BlogPostsDefinition>((s, _) => s.AddModuleOwnership<SharedEntity>()),
                TestHost.Enabled("Modules:Alpha", "Modules:BlogPosts")));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll(nameof(SharedEntity), "'alpha'", "'blog-posts'");
        }

        [Fact]
        public void AddModules_ModuleOwningAnEntityTwice_Starts()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((s, _) => s.AddModuleOwnership<SharedEntity>().AddModuleOwnership<SharedEntity>()),
                TestHost.Enabled("Modules:Alpha"));

            host.Services.GetServices<ModuleOwnership>().Select(x => x.ModuleId).Distinct().ShouldBe(["alpha"]);
        }

        [Fact]
        public void AddModules_ModuleHandlingAMessageTwice_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>(
                    (_, _) => { },
                    c => c
                        .Handle<AlphaMessage, AlphaMessageHandler>()
                        .Handle<AlphaMessage, OtherAlphaMessageHandler>()),
                TestHost.Enabled("Modules:Alpha")));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("alpha.on.alpha.alpha-message", nameof(AlphaMessageHandler), nameof(OtherAlphaMessageHandler));
        }

        [Fact]
        public void AddModules_ModulesHandlingTheSameMessage_Start()
        {
            using var host = TestHost.Build(
                m => m
                    .Module<AlphaDefinition>((_, _) => { }, c => c.Handle<SampleMessage, SampleMessageHandler>())
                    .Module<BlogPostsDefinition>((_, _) => { }, c => c.Handle<SampleMessage, OtherSampleMessageHandler>())
                    .Module<SamplesModuleDefinition>((_, _) => { }),
                TestHost.Enabled("Modules:Alpha", "Modules:BlogPosts", "Modules:Samples"));

            host.Services.GetServices<MessageHandlerRegistration>().Select(x => x.QueueName)
                .ShouldBe(["alpha.on.samples.sample-message", "blog-posts.on.samples.sample-message"], ignoreOrder: true);
        }

        [Fact]
        public void AddModules_CommandScheduledTwice_Refuses()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>(
                    (_, _) => { },
                    c => c.Schedule<AlphaCommand>("0 3 * * *").Schedule<AlphaCommand>("0 4 * * *")),
                TestHost.Enabled("Modules:Alpha")));

            exception.Problems.ShouldHaveSingleItem().ShouldContainAll("'alpha.alpha-command'");
        }

        [Fact]
        public void AddModules_SeveralDefinitionProblems_AreReportedTogether()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m
                    .Module<UpperCaseIdDefinition>((_, _) => { })
                    .Module<ModulesIdDefinition>((_, _) => { })
                    .Module<RequiresGhostDefinition>((_, _) => { })
                    .Module<WrongPermissionsDefinition>((_, _) => { }),
                new Dictionary<string, string?> { ["Modules:Perms:Enabled"] = "maybe" }));

            exception.Problems.Count.ShouldBe(8);
            exception.Message.ShouldStartWith("The application cannot start:");
            foreach (var problem in exception.Problems)
                exception.Message.ShouldContain($"- {problem}");
        }

        [Fact]
        public void AddModules_SeveralRegistrationProblems_AreReportedTogether()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m
                    .Module<AlphaDefinition>(
                        (s, _) => s.AddModuleOwnership<SharedEntity>(),
                        c => c
                            .Handle<SampleMessage, SampleMessageHandler>()
                            .Handle<SampleMessage, OtherSampleMessageHandler>()
                            .Schedule<AlphaCommand>("0 3 * * *")
                            .Schedule<AlphaCommand>("0 4 * * *"))
                    .Module<BlogPostsDefinition>((s, _) => s.AddModuleOwnership<SharedEntity>())
                    // Declared, not active: it only tells which module the message belongs to
                    .Module<SamplesModuleDefinition>((_, _) => { }),
                TestHost.Enabled("Modules:Alpha", "Modules:BlogPosts")));

            exception.Problems.Count.ShouldBe(3);
        }

        [Fact]
        public void AddModules_CalledTwice_Refuses()
        {
            var builder = TestHost.CreateBuilder();
            builder.AddModules(m => m.Module<AlphaDefinition>((_, _) => { }));

            Should.Throw<InvalidOperationException>(() => builder.AddModules(m => m.Module<BetaDefinition>((_, _) => { })));
        }

        [Fact]
        public void AddModules_ServiceThatCannotBeBuilt_RefusesToBuildTheHostInProduction()
        {
            var builder = TestHost.CreateBuilder(TestHost.Enabled("Modules:Alpha"), Environments.Production);
            builder.AddModules(m => m.Module<AlphaDefinition>((s, _) => s.AddSingleton<NeedsMissingService>()));

            // Never resolved: without ValidateOnBuild the error would wait for its first use
            Should.Throw<AggregateException>(() => builder.Build());
        }

        [Fact]
        public void AddModules_ServiceThatCannotBeBuilt_RefusesToBuildTheHostInDevelopment()
        {
            var builder = TestHost.CreateBuilder(TestHost.Enabled("Modules:Alpha"), Environments.Development);
            builder.AddModules(m => m.Module<AlphaDefinition>((s, _) => s.AddSingleton<NeedsMissingService>()));

            Should.Throw<AggregateException>(() => builder.Build());
        }

        [Fact]
        public void AddModules_SingletonDependingOnAScopedService_RefusesToBuildTheHostInProduction()
        {
            var builder = TestHost.CreateBuilder(TestHost.Enabled("Modules:Alpha"));
            builder.AddModules(m => m.Module<AlphaDefinition>((s, _) => s
                .AddScoped<ScopedService>()
                .AddSingleton<SingletonUsingScoped>()));

            Should.Throw<AggregateException>(() => builder.Build());
        }

        [Fact]
        public void AddModules_ServiceThatCanBeBuilt_BuildsTheHost()
        {
            var builder = TestHost.CreateBuilder(TestHost.Enabled("Modules:Alpha"));
            builder.AddModules(m => m.Module<AlphaDefinition>((s, _) => s
                .AddScoped<ScopedService>()
                .AddScoped<ScopedUsingScoped>()));

            using var host = builder.Build();
        }

        [Fact]
        public async Task AddModules_DisabledModule_NeverLoadsItsImplementationAssembly()
        {
            var assemblies = await SamplesHostProcess.LoadedAssembliesAsync(enabled: false, TestContext.Current.CancellationToken);

            assemblies.ShouldNotContain("MGremy.Platform.TestModules.Samples.Services");
        }

        [Fact]
        public async Task AddModules_ActiveModule_LoadsItsImplementationAssembly()
        {
            // The control of the test above: the same host does load the assembly once the module is active
            var assemblies = await SamplesHostProcess.LoadedAssembliesAsync(enabled: true, TestContext.Current.CancellationToken);

            assemblies.ShouldContain("MGremy.Platform.TestModules.Samples.Services");
        }

        private static void Declare(ModulesBuilder modules, Type definition)
        {
            typeof(ModulesBuilder)
                .GetMethod(nameof(ModulesBuilder.Module))!
                .MakeGenericMethod(definition)
                .Invoke(modules, [new Action<IServiceCollection, IConfigurationSection>((_, _) => { }), null]);
        }

        private sealed class RemoteClient;

        private sealed class DisabledMarker;

        private sealed class SharedEntity;

        private sealed class ScopedService;

        private sealed class ScopedUsingScoped(ScopedService service)
        {
            public ScopedService Service { get; } = service;
        }

        private sealed class SingletonUsingScoped(ScopedService service)
        {
            public ScopedService Service { get; } = service;
        }

        private sealed class NeedsMissingService(MissingService service)
        {
            public MissingService Service { get; } = service;
        }

        private sealed class MissingService;
    }
}
