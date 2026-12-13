using System.Diagnostics.CodeAnalysis;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

internal sealed class OptionalService : IOptionalService
{
    private readonly IServiceProvider _services;

    public OptionalService(IServiceProvider services)
    {
        _services = services;
    }

    public bool TryGet<T>([NotNullWhen(true)] out T? service)
    {
        service = _services.GetService<T>();

        return service is not null;
    }
}
