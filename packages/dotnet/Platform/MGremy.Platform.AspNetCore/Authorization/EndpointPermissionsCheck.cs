using MGremy.Platform.AspNetCore.Modules;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.AspNetCore.Authorization;

/// <summary>
///     Refuses to start when an endpoint requires a permission nobody can be given. It runs once the host mapped all its
///     endpoints, and before the server listens.
/// </summary>
internal sealed class EndpointPermissionsCheck : IHostedLifecycleService
{
    private readonly IModuleState _modules;
    private readonly ModuleEndpointSources _sources;

    public EndpointPermissionsCheck(IModuleState modules, ModuleEndpointSources sources)
    {
        _modules = modules;
        _sources = sources;
    }

    public Task StartingAsync(CancellationToken cancellationToken)
    {
        if (_sources.DataSources is not { } dataSources)
            throw new PlatformStartupException(["The endpoints of the modules are not mapped: call app.UseModules()."]);

        var known = _modules.ActiveModules.SelectMany(x => x.Permissions).ToHashSet();

        var problems = (
                from endpoint in dataSources.SelectMany(x => x.Endpoints)
                from policy in endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                from requirement in policy.Requirements.OfType<PermissionRequirement>()
                where !known.Contains(requirement.Permission)
                select $"The endpoint '{endpoint.DisplayName}' requires the permission '{requirement.Permission}', which no active module defines.")
            .ToArray();

        return problems is [] ? Task.CompletedTask : throw new PlatformStartupException(problems);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StartedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StoppingAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
