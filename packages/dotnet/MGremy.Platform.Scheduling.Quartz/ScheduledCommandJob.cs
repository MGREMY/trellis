using System.Reflection;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Actors;
using MGremy.Platform.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>
///     The one job of the package, with no logic: it sends the command of a schedule as the system. The handler of the
///     command does the work.
/// </summary>
internal sealed class ScheduledCommandJob : IJob
{
    public const string JobNameKey = "job";

    private static readonly MethodInfo _send = typeof(IMessageBus).GetMethod(nameof(IMessageBus.SendAsync))!;

    private readonly IServiceScopeFactory _scopes;
    private readonly IEnumerable<ScheduleRegistration> _registrations;
    private readonly ILogger<ScheduledCommandJob> _logger;

    public ScheduledCommandJob(
        IServiceScopeFactory scopes,
        IEnumerable<ScheduleRegistration> registrations,
        ILogger<ScheduledCommandJob> logger)
    {
        _scopes = scopes;
        _registrations = registrations;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var name = context.MergedJobDataMap.GetString(JobNameKey);
        var registration = _registrations.FirstOrDefault(x => x.JobName == name);
        if (registration is null)
        {
            _logger.LogWarning("The job '{JobName}' is not registered any more: nothing was sent", name);

            return;
        }

        await using var scope = _scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<ActorContext>().Set(new SystemActor(registration.JobName));

        var command = Activator.CreateInstance(registration.CommandType)!;
        var send = (Task)_send.MakeGenericMethod(registration.CommandType)
            .Invoke(services.GetRequiredService<IMessageBus>(), [command, cancellationToken])!;
        await send;

        // The bus only sends what the unit of work saves, even when the command is the only change
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
    }
}
