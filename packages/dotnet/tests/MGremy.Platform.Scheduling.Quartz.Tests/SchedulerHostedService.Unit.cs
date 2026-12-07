using MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class SchedulerHostedServiceTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task StartAsync_InvalidCrons_ThrowsListingEveryBadJob()
        {
            // The database is never reached: the schedules are checked first
            await using var host = SchedulerHost.Create(
                "Host=localhost;Port=1;Database=none",
                new Recorder(),
                SchedulerHost.Schedule("blogs.ok", "0 3 * * *"),
                SchedulerHost.Schedule("blogs.bad-fields", "0 3 * *"),
                SchedulerHost.Schedule("blogs.both-days", "0 3 1 * MON"),
                SchedulerHost.Schedule("blogs.bad-minute", "99 3 * * *"));

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.Count.ShouldBe(3);
            exception.Problems.ShouldContain(x => x.Contains("'blogs.bad-fields'"));
            exception.Problems.ShouldContain(x => x.Contains("'blogs.both-days'"));
            exception.Problems.ShouldContain(x => x.Contains("'blogs.bad-minute'"));
            exception.Problems.ShouldNotContain(x => x.Contains("'blogs.ok'"));
        }
    }
}
