using MGremy.Platform.Messaging;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>Checks the schedules and the tables, brings the stored schedules in line with the registered ones, then starts Quartz.</summary>
internal sealed class SchedulerHostedService : IHostedService
{
    private static readonly string[] _tables =
    [
        "job_details", "triggers", "simple_triggers", "simprop_triggers", "cron_triggers", "blob_triggers", "calendars",
        "paused_trigger_grps", "paused_job_grps", "fired_triggers", "scheduler_state", "locks",
    ];

    private readonly ISchedulerFactory _factory;
    private readonly IReadOnlyList<ScheduleRegistration> _registrations;
    private readonly SchedulerConnection _connection;
    private IScheduler? _scheduler;

    public SchedulerHostedService(
        ISchedulerFactory factory,
        IEnumerable<ScheduleRegistration> registrations,
        SchedulerConnection connection)
    {
        _factory = factory;
        _registrations = registrations.ToList();
        _connection = connection;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var schedules = ConvertCrons();
        await EnsureTablesAsync(cancellationToken);

        _scheduler = await _factory.GetScheduler(cancellationToken);
        await ReconcileAsync(_scheduler, schedules, cancellationToken);
        await _scheduler.Start(cancellationToken);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_scheduler is not null)
            await _scheduler.Shutdown(true, cancellationToken);
    }

    private List<(ScheduleRegistration Registration, string Cron)> ConvertCrons()
    {
        var schedules = new List<(ScheduleRegistration, string)>();
        var problems = new List<string>();

        foreach (var registration in _registrations)
        {
            if (CronConverter.TryConvert(registration.Cron, out var cron, out var error)
                && CronExpression.TryParse(cron, out _))
                schedules.Add((registration, cron));
            else
                problems.Add($"The job '{registration.JobName}' has an invalid cron expression '{registration.Cron}': "
                             + (error.Length > 0 ? error : "Quartz does not accept it") + ".");
        }

        if (problems.Count > 0)
            throw new PlatformStartupException(problems);

        return schedules;
    }

    private async Task EnsureTablesAsync(CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(_connection.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = $1 AND table_name LIKE 'qrtz\\_%'",
            connection) { Parameters = { new NpgsqlParameter { Value = SchedulerSetup.Schema } } };

        var existing = new HashSet<string>();
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
                existing.Add(reader.GetString(0));
        }

        var missing = _tables.Where(x => !existing.Contains($"qrtz_{x}")).ToList();
        if (missing.Count > 0)
            throw new PlatformStartupException(
            [
                $"The Quartz tables are missing from the '{SchedulerSetup.Schema}' schema ({string.Join(", ", missing.Select(x => $"qrtz_{x}"))}): "
                + "run the quartz-postgresql.sql script of MGremy.Platform.Scheduling.Quartz in a migration of the application.",
            ]);
    }

    // Only the jobs of the package group are ever deleted or changed. A trigger already right is left alone, which keeps
    // its next fire time and so the catch-up of a missed run. Two Workers may do this at the same time.
    private static async Task ReconcileAsync(
        IScheduler scheduler,
        List<(ScheduleRegistration Registration, string Cron)> schedules,
        CancellationToken ct)
    {
        var registered = schedules.Select(x => x.Registration.JobName).ToHashSet();
        foreach (var key in await scheduler.GetJobKeys(GroupMatcher<JobKey>.GroupEquals(SchedulerSetup.Group), ct))
        {
            if (!registered.Contains(key.Name))
                await scheduler.DeleteJob(key, ct);
        }

        foreach (var (registration, cron) in schedules)
        {
            var jobKey = new JobKey(registration.JobName, SchedulerSetup.Group);
            var triggerKey = new TriggerKey(registration.JobName, SchedulerSetup.Group);
            var trigger = TriggerBuilder.Create()
                .WithIdentity(triggerKey)
                .ForJob(jobKey)
                .WithCronSchedule(cron, x => x.InTimeZone(TimeZoneInfo.Utc).WithMisfireInstruction(CronTriggerMisfireInstruction.FireAndProceed))
                .Build();

            var existing = await scheduler.GetTrigger(triggerKey, ct) as ICronTrigger;
            if (existing is null)
            {
                var job = JobBuilder.Create<ScheduledCommandJob>()
                    .WithIdentity(jobKey)
                    .UsingJobData(ScheduledCommandJob.JobNameKey, registration.JobName)
                    .Build();
                try
                {
                    await scheduler.ScheduleJob(job, trigger, default, ct);
                }
                catch (ObjectAlreadyExistsException)
                {
                    // Another Worker created it first
                }
            }
            else if (existing.CronExpressionString != cron || existing.TimeZone.Id != TimeZoneInfo.Utc.Id)
            {
                await scheduler.RescheduleJob(triggerKey, trigger, ct);
            }
        }
    }
}
