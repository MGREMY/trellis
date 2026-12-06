using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Data;

/// <summary>
///     Refuses to start on a database that is not up to date. Every registered <see cref="DbContext" /> is checked, before
///     any other hosted service starts (EF Core tools build the host without starting it, so they are not blocked).
/// </summary>
internal sealed class PendingMigrationsCheck : IHostedLifecycleService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IServiceCollection _services;

    public PendingMigrationsCheck(IServiceScopeFactory scopes, IServiceCollection services)
    {
        _scopes = scopes;
        _services = services;
    }

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        // Read at startup, not in AddModules: the host can register its context after its modules
        var contextTypes = _services
            .Where(x => !x.IsKeyedService && x.ServiceType.IsSubclassOf(typeof(DbContext)))
            .Select(x => x.ServiceType)
            .Distinct();

        await using var scope = _scopes.CreateAsyncScope();
        var problems = new List<string>();

        foreach (var contextType in contextTypes)
        {
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);

            if (!context.Database.IsRelational()) continue;

            var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken);
            problems.AddRange(pending.Select(x => $"The migration '{x}' of {contextType.Name} is not applied to the database."));
        }

        if (problems is not []) throw new PlatformStartupException(problems);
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
