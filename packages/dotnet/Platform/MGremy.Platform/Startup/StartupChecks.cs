using MGremy.Platform.Abstractions.Startup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Startup;

/// <summary>
///     Runs every <see cref="IStartupCheck" /> before the hosted services start, and refuses to start with all their
///     problems at once. EF Core tools build the host without starting it, so they are not blocked.
/// </summary>
internal sealed class StartupChecks : IHostedLifecycleService
{
    private readonly IServiceScopeFactory _scopes;

    public StartupChecks(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var problems = new List<string>();

        foreach (var check in scope.ServiceProvider.GetServices<IStartupCheck>())
            problems.AddRange(await check.CheckAsync(cancellationToken));

        PlatformStartupException.ThrowIfNotEmpty(problems);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
