using MGremy.Platform.Abstractions.Startup;
using MGremy.Platform.Abstractions.Startup.Extensions;
using MGremy.Platform.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Tests.Startup;

public sealed partial class StartupChecksTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task StartAsync_ChecksWithoutProblem_Starts()
        {
            var runs = new Runs();
            using var host = Build(runs, m => m.Module<AlphaDefinition>(module => module.Services.AddStartupCheck<PassingCheck>()));

            await host.StartAsync(Ct);
            await host.StopAsync(Ct);

            runs.Count.ShouldBe(1);
        }

        [Fact]
        public async Task StartAsync_SeveralChecksWithProblems_RefusesWithEveryProblem()
        {
            using var host = Build(new Runs(), m => m
                .Module<AlphaDefinition>(module => module.Services.AddStartupCheck<FirstFailingCheck>())
                .Module<BlogPostsDefinition>(module => module.Services.AddStartupCheck<SecondFailingCheck>()));

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.ShouldBe(["first", "second"]);
        }

        [Fact]
        public async Task StartAsync_CheckAddedByTwoModules_RunsOnce()
        {
            var runs = new Runs();
            using var host = Build(runs, m => m
                .Module<AlphaDefinition>(module => module.Services.AddStartupCheck<PassingCheck>())
                .Module<BlogPostsDefinition>(module => module.Services.AddStartupCheck<PassingCheck>()));

            await host.StartAsync(Ct);
            await host.StopAsync(Ct);

            runs.Count.ShouldBe(1);
        }

        [Fact]
        public async Task StartAsync_CheckOfADisabledModule_IsNotRun()
        {
            var runs = new Runs();
            using var host = Build(
                runs,
                m => m
                    .Module<AlphaDefinition>(_ => { })
                    .Module<BlogPostsDefinition>(module => module.Services.AddStartupCheck<PassingCheck>()),
                TestHost.Enabled("Modules:Alpha"));

            await host.StartAsync(Ct);
            await host.StopAsync(Ct);

            runs.Count.ShouldBe(0);
        }

        [Fact]
        public async Task StartAsync_CheckWithProblems_StartsNoOtherHostedService()
        {
            var other = new RecordingHostedService();
            using var host = Build(new Runs(), m => m.Module<AlphaDefinition>(module => module.Services
                .AddStartupCheck<FirstFailingCheck>()
                .AddSingleton<IHostedService>(other)));

            await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            other.Started.ShouldBeFalse();
        }

        private static IHost Build(
            Runs runs,
            Action<ModuleDeclarations> modules,
            IReadOnlyDictionary<string, string?>? settings = null)
        {
            var builder = TestHost.CreateBuilder(settings ?? TestHost.Enabled("Modules:Alpha", "Modules:BlogPosts"));
            builder.Services.AddSingleton(runs);
            builder.AddModules(modules);

            return builder.Build();
        }

        private sealed class Runs
        {
            public int Count { get; set; }
        }

        private sealed class PassingCheck(Runs runs) : IStartupCheck
        {
            public Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct)
            {
                runs.Count++;

                return Task.FromResult<IReadOnlyList<string>>([]);
            }
        }

        private sealed class FirstFailingCheck : IStartupCheck
        {
            public Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct) =>
                Task.FromResult<IReadOnlyList<string>>(["first"]);
        }

        private sealed class SecondFailingCheck : IStartupCheck
        {
            public Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct) =>
                Task.FromResult<IReadOnlyList<string>>(["second"]);
        }

        private sealed class RecordingHostedService : IHostedService
        {
            public bool Started { get; private set; }

            public Task StartAsync(CancellationToken cancellationToken)
            {
                Started = true;

                return Task.CompletedTask;
            }

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
    }
}
