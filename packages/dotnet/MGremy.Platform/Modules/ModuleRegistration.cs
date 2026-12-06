using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

/// <summary>
///     The module whose services are being registered. It travels in the service collection, so that an extension method
///     called by the module knows it without being told.
/// </summary>
internal sealed class ModuleRegistration
{
    public string? ModuleId { get; set; }

    public static string GetCurrentModuleId(IServiceCollection services)
    {
        var registration = services
            .Where(x => x.ServiceType == typeof(ModuleRegistration))
            .Select(x => x.ImplementationInstance)
            .OfType<ModuleRegistration>()
            .SingleOrDefault();

        return registration?.ModuleId
               ?? throw new InvalidOperationException("No module is being registered: call this method from the services of a module, in AddModules.");
    }
}
