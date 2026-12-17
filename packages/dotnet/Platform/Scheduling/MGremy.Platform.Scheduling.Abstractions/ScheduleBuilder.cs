using System.Text.Json;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Scheduling.Abstractions;

/// <summary>
///     Records the tasks of a module, without knowing the scheduler that will run them.
/// </summary>
internal sealed class ScheduleBuilder : IScheduleBuilder
{
    public IModuleBuilder Module { get; }

    public ScheduleBuilder(IModuleBuilder module)
    {
        Module = module;
    }

    public IScheduleBuilder Run<TTask>(string cron)
        where TTask : class, IScheduledTask
    {
        Module.Services.TryAddScoped<TTask>();

        return Schedule<TTask>(cron, (services, ct) => services.GetRequiredService<TTask>().RunAsync(ct));
    }

    public IScheduleBuilder Schedule<T>(string cron, Func<IServiceProvider, CancellationToken, Task> run)
    {
        var name = $"{Module.ModuleId}.{JsonNamingPolicy.KebabCaseLower.ConvertName(typeof(T).Name)}";

        // The modules register one after the other in the same collection: the one coming second sees the first one
        if (Module.Services.Any(x => x.ImplementationInstance is ScheduleRegistration registration && registration.Name == name))
        {
            Module.ReportProblem($"The task '{name}' is scheduled several times.");

            return this;
        }

        var configured = Module.Configuration[$"{SchedulingAbstractionsConstants.SchedulesSection}:{typeof(T).Name}"];

        Module.Services.AddSingleton(new ScheduleRegistration(
            Module.ModuleId,
            name,
            string.IsNullOrWhiteSpace(configured) ? cron : configured,
            run));

        return this;
    }
}
