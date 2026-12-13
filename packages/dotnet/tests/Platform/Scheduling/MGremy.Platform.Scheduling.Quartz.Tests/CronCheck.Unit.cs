using MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class CronCheckTests
{
    /// <summary>The schedules are kept in memory: the check runs before the scheduler starts.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task StartAsync_InvalidCrons_RefusesListingEveryBadTask()
        {
            await using var host = SchedulerHost.Create(null, new Recorder(), s =>
            {
                SchedulerHost.Task<Ok>(s, "0 3 * * *");
                SchedulerHost.Task<BadFields>(s, "0 3 * *");
                SchedulerHost.Task<BadMinute>(s, "99 3 * * *");
                SchedulerHost.Task<Quartz6Fields>(s, "0 0 3 * * ?");
            });

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.Count.ShouldBe(3);
            exception.Problems.ShouldContain(x => x.Contains("'test.bad-fields'"));
            exception.Problems.ShouldContain(x => x.Contains("'test.bad-minute'"));
            exception.Problems.ShouldContain(x => x.Contains("'test.quartz6-fields'"));
        }

        [Fact]
        public async Task StartAsync_ValidCrons_Starts()
        {
            await using var host = SchedulerHost.Create(null, new Recorder(), s =>
            {
                SchedulerHost.Task<Weekdays>(s, "*/15 9-17 * * MON-FRI");
                SchedulerHost.Task<Yearly>(s, "0 0 1 jan *");
            });

            await Should.NotThrowAsync(() => host.StartAsync(Ct));
            await host.StopAsync(Ct);
        }

        private sealed record Ok;

        private sealed record BadFields;

        private sealed record BadMinute;

        private sealed record Quartz6Fields;

        private sealed record Weekdays;

        private sealed record Yearly;
    }
}
