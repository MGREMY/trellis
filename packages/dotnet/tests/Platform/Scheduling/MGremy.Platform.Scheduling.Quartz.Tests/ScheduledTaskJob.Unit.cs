using MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class ScheduledTaskJobTests
{
    /// <summary>The schedules are kept in memory, and the tests fire the job themselves.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit : IAsyncLifetime
    {
        // Never due during a test
        private const string Never = "0 0 29 2 *";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly Recorder _recorder = new();
        private SchedulerHost _host = null!;

        public async ValueTask InitializeAsync()
        {
            _host = SchedulerHost.Create(null, _recorder, s =>
            {
                SchedulerHost.Task<Ping>(s, Never);
                SchedulerHost.Task<Pong>(s, Never);
            });
            await _host.StartAsync(Ct);
        }

        public async ValueTask DisposeAsync()
        {
            await _host.StopAsync(Ct);
            await _host.DisposeAsync();
        }

        [Fact]
        public async Task Execute_Task_RunsItAsTheSystemActorNamedAfterIt()
        {
            await FireAsync("test.ping");

            (await _recorder.WaitForAsync(1, Ct)).ShouldBeTrue();
            _recorder.Events.ShouldBe(["test.ping"]);
        }

        [Fact]
        public async Task Execute_TwoTasks_RunsEachAsItself()
        {
            await FireAsync("test.ping");
            await FireAsync("test.pong");

            (await _recorder.WaitForAsync(2, Ct)).ShouldBeTrue();
            _recorder.Events.ShouldBe(["test.ping", "test.pong"], ignoreOrder: true);
        }

        private async Task FireAsync(string name)
        {
            var scheduler = await _host.Services.GetRequiredService<ISchedulerFactory>().GetScheduler(Ct);

            await scheduler.TriggerJob(new JobKey(name, "scheduled-commands"), Ct);
        }
    }
}
