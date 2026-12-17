using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Scheduling.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     The one job of the package, with no logic: it runs the task of a schedule, in a new scope, as the system.
/// </summary>
internal sealed class ScheduledTaskJob : IJob
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IEnumerable<ScheduleRegistration> _registrations;
    private readonly ILogger<ScheduledTaskJob> _logger;

    public ScheduledTaskJob(
        IServiceScopeFactory scopes,
        IEnumerable<ScheduleRegistration> registrations,
        ILogger<ScheduledTaskJob> logger)
    {
        _scopes = scopes;
        _registrations = registrations;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var name = context.MergedJobDataMap.GetString(QuartzConstants.JobNameKey);
        var registration = _registrations.FirstOrDefault(x => x.Name == name);
        if (registration is null)
        {
            _logger.LogWarning("The task '{TaskName}' is not registered any more: nothing was run", name);

            return;
        }

        await using var scope = _scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<ActorContext>().Set(new SystemActor(registration.Name));

        await registration.RunAsync(services, cancellationToken);
    }
}
