using MGremy.Platform.Abstractions.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace MGremy.Platform.AspNetCore.Modules;

/// <summary>
///     Maps the endpoints of a module. The routes are relative to <c>/{id}</c>, every endpoint declares its API versions
///     (<c>HasApiVersion</c>) and requires an authenticated user unless it allows anonymous callers. A request with a
///     validator is validated before the endpoint runs.
/// </summary>
public sealed class ModuleEndpointRouteBuilder : IEndpointRouteBuilder
{
    private readonly IEndpointRouteBuilder _group;
    private readonly IModuleState _modules;

    /// <inheritdoc />
    public IServiceProvider ServiceProvider => _group.ServiceProvider;

    /// <inheritdoc />
    public ICollection<EndpointDataSource> DataSources => _group.DataSources;

    internal ModuleEndpointRouteBuilder(IEndpointRouteBuilder group, IModuleState modules)
    {
        _group = group;
        _modules = modules;
    }

    /// <summary>Tells whether a module is active, to map an endpoint that only exists with it.</summary>
    /// <param name="moduleId">The identifier of the module.</param>
    /// <returns><c>true</c> when the module is local or remote.</returns>
    public bool IsActive(string moduleId)
    {
        return _modules.IsActive(moduleId);
    }

    /// <inheritdoc />
    public IApplicationBuilder CreateApplicationBuilder()
    {
        return _group.CreateApplicationBuilder();
    }
}
