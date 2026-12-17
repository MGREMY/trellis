using MGremy.Platform.Scheduling.Abstractions;
using MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using MGremy.Tests.Shared.Database;

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class SchedulerHostedServiceTests
{
    /// <summary>Real PostgreSQL: every test has its database, where the store creates its tables.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(DatabaseCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        // Never due during a test: the tests move the fire times themselves
        private const string Never = "0 0 29 2 *";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly List<SchedulerHost> _hosts = [];
        private readonly Recorder _recorder = new();
        private TestDatabase _database = null!;

        public async ValueTask InitializeAsync()
        {
            _database = await TestDatabase.CreateAsync(containers, Ct);
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var host in _hosts)
                await host.DisposeAsync();

            await _database.DisposeAsync();
        }

        [Fact]
        public async Task Fire_DueJob_RunsTheTaskAsTheSystem()
        {
            await SeedAsync(Ping(Never));
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -1000, Ct);

            var host = NewHost(Ping(Never));
            await host.StartAsync(Ct);

            (await _recorder.WaitForAsync(1, Ct)).ShouldBeTrue();
            _recorder.Events.ShouldBe(["test.ping"]);
        }

        [Fact]
        public async Task Fire_TwoWorkersOnOneDatabase_ExecutesOnce()
        {
            await SeedAsync(Ping(Never));
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -1000, Ct);

            var first = NewHost(Ping(Never));
            var second = NewHost(Ping(Never));
            await Task.WhenAll(first.StartAsync(Ct), second.StartAsync(Ct));

            (await _recorder.WaitForAsync(1, Ct)).ShouldBeTrue();
            await Task.Delay(3000, Ct);
            _recorder.Events.ShouldBe(["test.ping"]);
            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["test.ping"]);
        }

        [Fact]
        public async Task Stop_TaskRunning_CancelsItsToken()
        {
            Action<IScheduleBuilder> schedules = s => s.Schedule<Ping>(Never, async (_, ct) =>
            {
                _recorder.Add("started");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(20), ct);
                }
                catch (OperationCanceledException)
                {
                    _recorder.Add("cancelled");
                    throw;
                }
            });
            await SeedAsync(schedules);
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -1000, Ct);
            var host = NewHost(schedules);
            await host.StartAsync(Ct);
            (await _recorder.WaitForAsync(1, Ct)).ShouldBeTrue();

            await host.StopAsync(Ct);

            _recorder.Events.ShouldBe(["started", "cancelled"]);
        }

        [Fact]
        public async Task Start_RunMissedWhileEveryWorkerWasDown_IsCaughtUpOnce()
        {
            await SeedAsync(Ping("* * * * *"));
            // Three hours of missed minutes
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -3 * 3600 * 1000, Ct);

            var host = NewHost(Ping("* * * * *"));
            await host.StartAsync(Ct);

            (await _recorder.WaitForAsync(1, Ct)).ShouldBeTrue();
            await Task.Delay(2000, Ct);
            _recorder.Events.ShouldBe(["test.ping"]);
        }

        [Fact]
        public async Task Start_RegistrationRemoved_DeletesItsJobAndKeepsTheOthers()
        {
            await SeedAsync(s => { Ping(Never)(s); SchedulerHost.Task<Pong>(s, Never); });
            await QuartzDatabase.ExecuteAsync(
                _database,
                $"""
                 INSERT INTO quartz_job_details
                     (sched_name, job_name, job_group, job_class_name, is_durable, is_nonconcurrent, is_update_data, requests_recovery)
                 VALUES ('{QuartzDatabase.SchedulerName}', 'foreign', 'other-owner', 'X', true, false, false, false)
                 """,
                Ct);

            var host = NewHost(Ping(Never));
            await host.StartAsync(Ct);

            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["foreign", "test.ping"]);
            (await QuartzDatabase.ScalarAsync(_database, "(SELECT count(*) FROM quartz_triggers)", Ct)).ShouldBe("1");
        }

        [Fact]
        public async Task Start_CronChanged_UpdatesTheTrigger()
        {
            await SeedAsync(Ping(Never));

            var host = NewHost(Ping("0 3 * * *"));
            await host.StartAsync(Ct);

            (await QuartzDatabase.ScalarAsync(_database, "(SELECT cron_expression FROM quartz_cron_triggers)", Ct))
                .ShouldBe("0 0 3 * * ?");
            (await QuartzDatabase.ScalarAsync(_database, "(SELECT time_zone_id FROM quartz_cron_triggers)", Ct))
                .ShouldBe("UTC");
        }

        [Fact]
        public async Task Start_CronUnchanged_KeepsTheNextFireTime()
        {
            await SeedAsync(Ping(Never));
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", 10 * 24 * 3600 * 1000L, Ct);
            var before = await QuartzDatabase.ScalarAsync(_database, "(SELECT next_fire_time FROM quartz_triggers)", Ct);

            var host = NewHost(Ping(Never));
            await host.StartAsync(Ct);

            (await QuartzDatabase.ScalarAsync(_database, "(SELECT next_fire_time FROM quartz_triggers)", Ct)).ShouldBe(before);
        }

        [Fact]
        public async Task Start_TwoWorkersAtOnce_ScheduleEachJobOnce()
        {
            Action<IScheduleBuilder> schedules = s => { Ping(Never)(s); SchedulerHost.Task<Pong>(s, Never); };

            var first = NewHost(schedules);
            var second = NewHost(schedules);
            await Task.WhenAll(first.StartAsync(Ct), second.StartAsync(Ct));

            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["test.ping", "test.pong"]);
            _recorder.Events.ShouldBeEmpty();
        }

        [Fact]
        public async Task Start_EmptyDatabase_CreatesTheTablesWithThePrefix()
        {
            var host = NewHost(Ping(Never));
            await host.StartAsync(Ct);

            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["test.ping"]);
            (await QuartzDatabase.ScalarAsync(
                    _database,
                    "(SELECT count(*) FROM information_schema.tables WHERE table_name LIKE 'qrtz%')",
                    Ct))
                .ShouldBe("0");
        }

        private static Action<IScheduleBuilder> Ping(string cron)
        {
            return s => SchedulerHost.Task<Ping>(s, cron);
        }

        private SchedulerHost NewHost(Action<IScheduleBuilder> schedules)
        {
            var host = SchedulerHost.Create(_database.ConnectionString, _recorder, schedules);
            _hosts.Add(host);

            return host;
        }

        // A first Worker that registers the schedules, then is stopped: the triggers stay in the database
        private async Task SeedAsync(Action<IScheduleBuilder> schedules)
        {
            var seed = SchedulerHost.Create(_database.ConnectionString, new Recorder(), schedules);
            await seed.StartAsync(Ct);
            await seed.StopAsync(Ct);
            await seed.DisposeAsync();
        }
    }
}
