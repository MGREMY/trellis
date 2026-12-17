using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Scheduling.Abstractions.Tests;

public sealed partial class ScheduleBuilderTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private const string Cron = "0 3 * * *";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public void Schedule_Type_NamesTheTaskAfterTheModuleAndTheType()
        {
            var registration = Registrations(s => s.Schedule<NightlyCleanup>(Cron, (_, _) => Task.CompletedTask)).Single();

            registration.ModuleId.ShouldBe("blogs");
            registration.Name.ShouldBe("blogs.nightly-cleanup");
            registration.Cron.ShouldBe(Cron);
        }

        [Fact]
        public void Schedule_CronInTheConfigurationOfTheModule_ReplacesTheOneOfTheCode()
        {
            var registration = Registrations(
                    s => s.Schedule<NightlyCleanup>(Cron, (_, _) => Task.CompletedTask),
                    new() { ["Modules:Blogs:Schedules:NightlyCleanup"] = "0 4 * * *" })
                .Single();

            registration.Cron.ShouldBe("0 4 * * *");
        }

        [Fact]
        public void Schedule_BlankCronInTheConfiguration_KeepsTheOneOfTheCode()
        {
            var registration = Registrations(
                    s => s.Schedule<NightlyCleanup>(Cron, (_, _) => Task.CompletedTask),
                    new() { ["Modules:Blogs:Schedules:NightlyCleanup"] = " " })
                .Single();

            registration.Cron.ShouldBe(Cron);
        }

        [Fact]
        public void Schedule_SameTypeTwice_IsReported()
        {
            var exception = Should.Throw<PlatformStartupException>(() => Registrations(s => s
                .Schedule<NightlyCleanup>(Cron, (_, _) => Task.CompletedTask)
                .Schedule<NightlyCleanup>("0 4 * * *", (_, _) => Task.CompletedTask)));

            exception.Problems.ShouldHaveSingleItem().ShouldContain("'blogs.nightly-cleanup'");
        }

        [Fact]
        public void Schedule_DisabledModule_SchedulesNothing()
        {
            Registrations(
                    s => s.Schedule<NightlyCleanup>(Cron, (_, _) => Task.CompletedTask),
                    new() { ["Modules:Blogs:Enabled"] = "false" })
                .ShouldBeEmpty();
        }

        [Fact]
        public async Task Run_Task_ResolvesItFromTheScopeAndRunsIt()
        {
            var services = Services(s => s.Run<CountingTask>(Cron));
            await using var provider = services.BuildServiceProvider();
            var registration = provider.GetServices<ScheduleRegistration>().Single();
            await using var scope = provider.CreateAsyncScope();

            await registration.RunAsync(scope.ServiceProvider, Ct);

            registration.Name.ShouldBe("blogs.counting-task");
            scope.ServiceProvider.GetRequiredService<CountingTask>().Runs.ShouldBe(1);
        }

        private static List<ScheduleRegistration> Registrations(
            Action<IScheduleBuilder> schedules,
            Dictionary<string, string?>? configuration = null)
        {
            using var provider = Services(schedules, configuration).BuildServiceProvider();

            return [.. provider.GetServices<ScheduleRegistration>()];
        }

        private static IServiceCollection Services(
            Action<IScheduleBuilder> schedules,
            Dictionary<string, string?>? configuration = null)
        {
            var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Modules:Blogs:Enabled"] = "true" });
            builder.Configuration.AddInMemoryCollection(configuration ?? []);
            builder.AddModules(m => m.Module<BlogsDefinition>(module => module.AddSchedules(schedules)));

            return builder.Services;
        }

        private sealed record NightlyCleanup;

        private sealed class CountingTask : IScheduledTask
        {
            public int Runs { get; private set; }

            public Task RunAsync(CancellationToken ct)
            {
                Runs++;

                return Task.CompletedTask;
            }
        }

        private sealed class BlogsDefinition : IModuleDefinition
        {
            public string Id => "blogs";
            public IReadOnlyList<string> Requires => [];
            public IReadOnlyList<string> Optional => [];
            public IReadOnlyList<string> Permissions => [];
        }
    }
}
