using System.Diagnostics.CodeAnalysis;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

internal sealed class OptionalService<T> : IOptionalService<T>
    where T : class
{
    private readonly IServiceProvider _services;

    public bool IsActive { get; }

    public OptionalService(IModuleState modules, IServiceProvider services)
    {
        _services = services;
        IsActive = modules.IsActive<T>();
    }

    public bool TryGet([NotNullWhen(true)] out T? service)
    {
        // Required: an active module that does not register its service is a bug, not an inactive module
        service = IsActive ? _services.GetRequiredService<T>() : null;

        return service is not null;
    }
}
