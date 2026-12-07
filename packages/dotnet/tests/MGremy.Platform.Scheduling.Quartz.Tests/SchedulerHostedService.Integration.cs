using MGremy.Platform.Messaging;
using MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using MGremy.Tests.Shared.Database;

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class SchedulerHostedServiceTests
{
    /// <summary>Real PostgreSQL: every test has its database, with the tables created by the script of the package.</summary>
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
        public async Task Fire_DueJob_SendsTheCommandAsTheSystemThenSaves()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await SeedAsync(SchedulerHost.Schedule("test.ping", Never));
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -1000, Ct);

            var host = NewHost(SchedulerHost.Schedule("test.ping", Never));
            await host.StartAsync(Ct);

            (await _recorder.WaitForAsync(2, Ct)).ShouldBeTrue();
            _recorder.Events.ShouldBe(["send:Ping:test.ping", "save"]);
        }

        [Fact]
        public async Task Fire_TwoWorkersOnOneDatabase_ExecutesOnce()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await SeedAsync(SchedulerHost.Schedule("test.ping", Never));
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -1000, Ct);

            var first = NewHost(SchedulerHost.Schedule("test.ping", Never));
            var second = NewHost(SchedulerHost.Schedule("test.ping", Never));
            await Task.WhenAll(first.StartAsync(Ct), second.StartAsync(Ct));

            (await _recorder.WaitForAsync(2, Ct)).ShouldBeTrue();
            await Task.Delay(3000, Ct);
            _recorder.Events.ShouldBe(["send:Ping:test.ping", "save"]);
            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["test.ping"]);
        }

        [Fact]
        public async Task Start_RunMissedWhileEveryWorkerWasDown_IsCaughtUpOnce()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await SeedAsync(SchedulerHost.Schedule("test.ping", "* * * * *"));
            // Three hours of missed minutes
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", -3 * 3600 * 1000, Ct);

            var host = NewHost(SchedulerHost.Schedule("test.ping", "* * * * *"));
            await host.StartAsync(Ct);

            (await _recorder.WaitForAsync(2, Ct)).ShouldBeTrue();
            await Task.Delay(2000, Ct);
            _recorder.Events.ShouldBe(["send:Ping:test.ping", "save"]);
        }

        [Fact]
        public async Task Start_RegistrationRemoved_DeletesItsJobAndKeepsTheOthers()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await SeedAsync(SchedulerHost.Schedule("test.ping", Never), SchedulerHost.Schedule("test.gone", Never));
            await QuartzDatabase.ExecuteAsync(
                _database,
                $"""
                 INSERT INTO quartz.qrtz_job_details
                     (sched_name, job_name, job_group, job_class_name, is_durable, is_nonconcurrent, is_update_data, requests_recovery)
                 VALUES ('{QuartzDatabase.SchedulerName}', 'foreign', 'other-owner', 'X', true, false, false, false)
                 """,
                Ct);

            var host = NewHost(SchedulerHost.Schedule("test.ping", Never));
            await host.StartAsync(Ct);

            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["foreign", "test.ping"]);
            (await QuartzDatabase.ScalarAsync(_database, "(SELECT count(*) FROM quartz.qrtz_triggers)", Ct)).ShouldBe("1");
        }

        [Fact]
        public async Task Start_CronChanged_UpdatesTheTrigger()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await SeedAsync(SchedulerHost.Schedule("test.ping", Never));

            var host = NewHost(SchedulerHost.Schedule("test.ping", "0 3 * * *"));
            await host.StartAsync(Ct);

            (await QuartzDatabase.ScalarAsync(_database, "(SELECT cron_expression FROM quartz.qrtz_cron_triggers)", Ct))
                .ShouldBe("0 0 3 * * ?");
            (await QuartzDatabase.ScalarAsync(_database, "(SELECT time_zone_id FROM quartz.qrtz_cron_triggers)", Ct))
                .ShouldBe("UTC");
        }

        [Fact]
        public async Task Start_CronUnchanged_KeepsTheNextFireTime()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await SeedAsync(SchedulerHost.Schedule("test.ping", Never));
            await QuartzDatabase.SetNextFireAsync(_database, "test.ping", 10 * 24 * 3600 * 1000L, Ct);
            var before = await QuartzDatabase.ScalarAsync(_database, "(SELECT next_fire_time FROM quartz.qrtz_triggers)", Ct);

            var host = NewHost(SchedulerHost.Schedule("test.ping", Never));
            await host.StartAsync(Ct);

            (await QuartzDatabase.ScalarAsync(_database, "(SELECT next_fire_time FROM quartz.qrtz_triggers)", Ct)).ShouldBe(before);
        }

        [Fact]
        public async Task Start_TwoWorkersAtOnce_ScheduleEachJobOnce()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            var schedules = new[] { SchedulerHost.Schedule("test.ping", Never), SchedulerHost.Schedule("test.pong", Never, typeof(Pong)) };

            var first = NewHost(schedules);
            var second = NewHost(schedules);
            await Task.WhenAll(first.StartAsync(Ct), second.StartAsync(Ct));

            (await QuartzDatabase.JobsAsync(_database, Ct)).ShouldBe(["test.ping", "test.pong"]);
            _recorder.Events.ShouldBeEmpty();
        }

        [Fact]
        public async Task Start_TablesMissing_ThrowsPointingToTheScript()
        {
            var host = NewHost(SchedulerHost.Schedule("test.ping", Never));

            var exception = await Should.ThrowAsync<PlatformStartupException>(() => host.StartAsync(Ct));

            exception.Problems.Single().ShouldContain("qrtz_job_details");
            exception.Problems.Single().ShouldContain("quartz-postgresql.sql");
        }

        [Fact]
        public async Task Script_RunTwice_ChangesNothing()
        {
            await QuartzDatabase.CreateTablesAsync(_database, Ct);
            await QuartzDatabase.CreateTablesAsync(_database, Ct);

            (await QuartzDatabase.ScalarAsync(_database, "(SELECT count(*) FROM information_schema.tables WHERE table_schema = 'quartz')",
                Ct)).ShouldBe("16");
        }

        private SchedulerHost NewHost(params ScheduleRegistration[] schedules)
        {
            var host = SchedulerHost.Create(_database.ConnectionString, _recorder, schedules);
            _hosts.Add(host);

            return host;
        }

        // A first Worker that registers the schedules, then is stopped: the triggers stay in the database
        private async Task SeedAsync(params ScheduleRegistration[] schedules)
        {
            var seed = SchedulerHost.Create(_database.ConnectionString, new Recorder(), schedules);
            await seed.StartAsync(Ct);
            await seed.StopAsync(Ct);
            await seed.DisposeAsync();
        }
    }
}
