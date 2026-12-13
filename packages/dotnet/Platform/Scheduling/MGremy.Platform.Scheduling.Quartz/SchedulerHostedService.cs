using MGremy.Platform.Scheduling.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     Brings the stored schedules in line with the registered ones, then starts Quartz. The crons are already checked by
///     <see cref="CronCheck" />, which runs before the hosted services start.
/// </summary>
internal sealed class SchedulerHostedService : IHostedService
{
    private readonly ISchedulerFactory _factory;
    private readonly IReadOnlyList<ScheduleRegistration> _registrations;
    private readonly string _group;
    private IScheduler? _scheduler;

    public SchedulerHostedService(
        ISchedulerFactory factory,
        IEnumerable<ScheduleRegistration> registrations,
        IOptions<QuartzSchedulingOption> option)
    {
        _factory = factory;
        _registrations = registrations.ToList();
        _group = option.Value.Group;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var schedules = ConvertCrons();

        _scheduler = await _factory.GetScheduler(cancellationToken);
        await ReconcileAsync(_scheduler, schedules, cancellationToken);
        await _scheduler.Start(cancellationToken);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_scheduler is not null)
            await _scheduler.Shutdown(true, cancellationToken);
    }

    // The modules write the 5-field Unix cron; Quartz stores and compares its own 6-field form
    private List<(ScheduleRegistration Registration, string Cron)> ConvertCrons()
    {
        return
        [
            .. _registrations.Select(x => (x, CronExpression.Parse(x.Cron, CronFormat.Unix).CronExpressionString))
        ];
    }

    // Only the jobs of the package group are ever deleted or changed. A trigger already right is left alone, which keeps
    // its next fire time and so the catch-up of a missed run. Two Workers may do this at the same time.
    private async Task ReconcileAsync(
        IScheduler scheduler,
        List<(ScheduleRegistration Registration, string Cron)> schedules,
        CancellationToken ct)
    {
        var registered = schedules.Select(x => x.Registration.Name).ToHashSet();
        foreach (var key in await scheduler.GetJobKeys(GroupMatcher<JobKey>.GroupEquals(_group), ct))
        {
            if (!registered.Contains(key.Name))
                await scheduler.DeleteJob(key, ct);
        }

        foreach (var (registration, cron) in schedules)
        {
            var jobKey = new JobKey(registration.Name, _group);
            var triggerKey = new TriggerKey(registration.Name, _group);
            var trigger = TriggerBuilder.Create()
                .WithIdentity(triggerKey)
                .ForJob(jobKey)
                .WithCronSchedule(cron, x => x.InTimeZone(TimeZoneInfo.Utc).WithMisfireInstruction(CronTriggerMisfireInstruction.FireAndProceed))
                .Build();

            var existing = await scheduler.GetTrigger(triggerKey, ct) as ICronTrigger;
            if (existing is null)
            {
                var job = JobBuilder.Create<ScheduledTaskJob>()
                    .WithIdentity(jobKey)
                    .UsingJobData(QuartzConstants.JobNameKey, registration.Name)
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
